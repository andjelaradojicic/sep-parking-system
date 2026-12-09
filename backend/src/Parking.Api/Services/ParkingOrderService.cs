using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Data.Configurations;
using Parking.Api.Domain;
using Parking.Api.Payments;
using Sep.Shared.Errors;

namespace Parking.Api.Services;

public sealed class ParkingOrderService(
    ParkingDbContext db, ParkingQuoteService quotes, PspClient psp, TimeProvider clock)
{
    public async Task<CreateParkingOrderResponse> CreateAsync(
        Guid userId, Guid requestKey, CreateParkingOrderRequest request, CancellationToken ct)
    {
        var order = await FindAsync(userId, requestKey, ct)
            ?? await SaveOrderAsync(userId, requestKey, request, ct);

        if (order.ParkingZoneId != request.ZoneId || order.VehicleId != request.VehicleId ||
            order.DurationMinutes != request.DurationMinutes)
        {
            throw new DomainException(StatusCodes.Status409Conflict, "DUPLICATE_ORDER",
                "Isti ključ zahteva već je upotrebljen za različite podatke naloga.");
        }

        if (order.Status != ParkingOrderStatus.PENDING_PAYMENT)
            throw new DomainException(StatusCodes.Status409Conflict, "INVALID_STATE", "Nalog je već završen.");

        var payment = order.Payment ?? await InitializePaymentAsync(order, ct);
        return new CreateParkingOrderResponse(
            order.Id, order.MerchantOrderId, order.Amount, order.Currency, payment.CheckoutUrl);
    }

    private Task<ParkingOrder?> FindAsync(Guid userId, Guid requestKey, CancellationToken ct) =>
        db.ParkingOrders.AsNoTracking().Include(x => x.Payment)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.RequestKey == requestKey, ct);

    private async Task<ParkingOrder> SaveOrderAsync(
        Guid userId, Guid requestKey, CreateParkingOrderRequest request, CancellationToken ct)
    {
        if (!await db.Vehicles.AnyAsync(x => x.Id == request.VehicleId && x.UserId == userId, ct))
            throw VehicleNotFound();

        var quote = await quotes.QuoteAsync(new ParkingQuoteRequest(request.ZoneId, request.DurationMinutes), ct);
        if (quote.Amount <= 0)
            throw new DomainException(StatusCodes.Status400BadRequest, "ZONE_RULE_VIOLATION",
                "Cena za izabrano trajanje mora biti veća od nule.");

        // The unique indexes arbitrate concurrent requests, including a rare random ID collision.
        for (var attempt = 0; ; attempt++)
        {
            var order = new ParkingOrder(clock.GetUtcNow())
            {
                Id = Guid.NewGuid(),
                RequestKey = requestKey,
                MerchantOrderId = $"PARK-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6))}",
                UserId = userId,
                VehicleId = request.VehicleId,
                ParkingZoneId = request.ZoneId,
                DurationMinutes = request.DurationMinutes,
                Amount = quote.Amount,
                Currency = quote.Currency
            };
            db.ParkingOrders.Add(order);
            try
            {
                await db.SaveChangesAsync(ct);
                return order;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: ParkingOrderConfiguration.RequestKeyIndex
            })
            {
                db.Entry(order).State = EntityState.Detached;
                return await FindAsync(userId, requestKey, ct) ?? throw new InvalidOperationException(
                    "Idempotency key exists without a parking order.");
            }
            catch (DbUpdateException ex) when (attempt < 2 && ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: ParkingOrderConfiguration.MerchantOrderIndex
            })
            {
                db.Entry(order).State = EntityState.Detached;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation,
                ConstraintName: ParkingOrderConfiguration.VehicleForeignKey
            })
            {
                throw VehicleNotFound();
            }
        }
    }

    private async Task<PaymentRecord> InitializePaymentAsync(ParkingOrder order, CancellationToken ct)
    {
        var transaction = await psp.CreateAsync(new PspCreateTransactionRequest(order.MerchantOrderId,
            clock.GetUtcNow(), order.Amount, order.Currency, $"Parking ({order.DurationMinutes} min)"), ct);
        var now = clock.GetUtcNow();
        var payment = new PaymentRecord
        {
            Id = Guid.NewGuid(),
            ParkingOrderId = order.Id,
            PspTransactionId = transaction.TransactionId,
            CheckoutUrl = transaction.CheckoutUrl,
            Amount = order.Amount,
            Currency = order.Currency,
            Status = transaction.Status,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.PaymentRecords.Add(payment);

        try
        {
            await db.SaveChangesAsync(ct);
            return payment;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: PaymentRecordConfiguration.OrderIndex or PaymentRecordConfiguration.TransactionIndex
        })
        {
            var existing = await db.PaymentRecords.AsNoTracking()
                .SingleOrDefaultAsync(x => x.ParkingOrderId == order.Id, ct);
            if (existing?.PspTransactionId == transaction.TransactionId)
                return existing;

            throw new DomainException(StatusCodes.Status409Conflict, "DUPLICATE_ORDER",
                "PSP transakcija se ne poklapa sa parking nalogom.");
        }
    }

    private static DomainException VehicleNotFound() =>
        new(StatusCodes.Status404NotFound, "VEHICLE_NOT_FOUND", "Vozilo nije pronađeno.");
}
