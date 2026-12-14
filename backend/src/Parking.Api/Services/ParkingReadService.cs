using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Domain;
using Parking.Api.Payments;
using Sep.Shared.Errors;

namespace Parking.Api.Services;

public sealed class ParkingReadService(ParkingDbContext db, PspClient psp, TimeProvider clock)
{
    private const int HistoryPageSize = 20;

    public async Task<ParkingOrderStatusResponse> GetOrderStatusAsync(Guid userId, string merchantOrderId,
        CancellationToken ct)
    {
        var order = await ReadOrderAsync(userId, merchantOrderId, ct);
        PspTransactionDetails? observation = null;
        if (order.Status == ParkingOrderStatus.PENDING_PAYMENT && order.TransactionId is Guid transactionId)
        {
            observation = await ObservePspAsync(transactionId, ct);
            // A signed notification can have committed while the read-only PSP request was in flight.
            order = await ReadOrderAsync(userId, merchantOrderId, ct);
        }

        var pending = order.Status == ParkingOrderStatus.PENDING_PAYMENT;
        var matchingObservation = pending && observation is not null && observation.TransactionId == order.TransactionId &&
            observation.MerchantOrderId == order.MerchantOrderId &&
            observation.Amount == order.Amount && observation.Currency == order.Currency ? observation : null;
        var pspStatus = pending ? matchingObservation?.Status : order.PaymentStatus;
        var method = matchingObservation?.PaymentMethod ?? order.PaymentMethod;

        return new(order.MerchantOrderId, order.Status.ToString(), pspStatus, method, order.Amount,
            AmountText(order.Amount), order.Currency);
    }

    private async Task<OrderSnapshot> ReadOrderAsync(Guid userId, string merchantOrderId, CancellationToken ct) =>
        await db.ParkingOrders.AsNoTracking()
            .Where(x => x.UserId == userId && x.MerchantOrderId == merchantOrderId)
            .Select(x => new OrderSnapshot(x.MerchantOrderId, x.Status, x.Amount, x.Currency,
                x.Payment == null ? null : x.Payment.PspTransactionId,
                x.Payment == null ? null : x.Payment.PaymentMethod,
                x.Payment == null ? null : x.Payment.Status))
            .SingleOrDefaultAsync(ct)
        ?? throw new DomainException(StatusCodes.Status404NotFound, "NOT_FOUND", "Parking nalog nije pronađen.");

    private async Task<PspTransactionDetails?> ObservePspAsync(Guid transactionId, CancellationToken ct)
    {
        try
        {
            return await psp.GetAsync(transactionId, ct);
        }
        catch (DomainException ex) when (ex.StatusCode == StatusCodes.Status502BadGateway)
        {
            // Keep the local order readable when the PSP is unavailable.
            return null;
        }
    }

    private sealed record OrderSnapshot(string MerchantOrderId, ParkingOrderStatus Status, decimal Amount,
        string Currency, Guid? TransactionId, string? PaymentMethod, string? PaymentStatus);

    public async Task<ActiveParkingSessionResponse[]> GetActiveSessionsAsync(Guid userId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var rows = await (from session in db.ParkingSessions.AsNoTracking()
            join order in db.ParkingOrders.AsNoTracking() on session.ParkingOrderId equals order.Id
            join vehicle in db.Vehicles.AsNoTracking() on session.VehicleId equals vehicle.Id
            join zone in db.ParkingZones.AsNoTracking() on session.ParkingZoneId equals zone.Id
            where session.UserId == userId && order.UserId == userId &&
                session.StartsAt <= now && session.ExpiresAt > now
            orderby session.ExpiresAt, session.Id
            select new { session.Id, order.MerchantOrderId, zone.Name, vehicle.RegistrationNumber, session.StartsAt, session.ExpiresAt })
            .ToListAsync(ct);

        var calculatedAt = clock.GetUtcNow();
        return rows.Where(x => x.ExpiresAt > calculatedAt)
            .Select(x => new ActiveParkingSessionResponse(x.Id, x.MerchantOrderId, x.Name,
                x.RegistrationNumber, x.StartsAt, x.ExpiresAt, (long)Math.Ceiling((x.ExpiresAt - calculatedAt).TotalSeconds)))
            .ToArray();
    }

    public async Task<ParkingHistoryResponse> GetHistoryAsync(Guid userId, int page, CancellationToken ct)
    {
        var rows = await (from order in db.ParkingOrders.AsNoTracking()
            join vehicle in db.Vehicles.AsNoTracking() on order.VehicleId equals vehicle.Id
            join zone in db.ParkingZones.AsNoTracking() on order.ParkingZoneId equals zone.Id
            where order.UserId == userId
            orderby order.CreatedAt descending, order.Id descending
            select new
            {
                order.MerchantOrderId, zone.Name, vehicle.RegistrationNumber, order.DurationMinutes,
                order.Amount, order.Currency, order.Status, order.CreatedAt, order.UpdatedAt,
                PaymentStatus = order.Payment == null ? null : order.Payment.Status,
                PaymentMethod = order.Payment == null ? null : order.Payment.PaymentMethod
            }).Skip((page - 1) * HistoryPageSize).Take(HistoryPageSize + 1).ToListAsync(ct);

        return new(rows.Take(HistoryPageSize).Select(x => new ParkingHistoryItem(x.MerchantOrderId,
            x.Name, x.RegistrationNumber, x.DurationMinutes, x.Amount, AmountText(x.Amount),
            x.Currency, x.Status.ToString(), x.PaymentStatus, x.PaymentMethod, x.CreatedAt, x.UpdatedAt))
            .ToArray(), page, rows.Count > HistoryPageSize);
    }

    private static string AmountText(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);
}
