using Microsoft.EntityFrameworkCore;
using Npgsql;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Data.Configurations;
using Parking.Api.Domain;
using Sep.Shared.Errors;

namespace Parking.Api.Services;

public sealed class PaymentNotificationService(
    ParkingDbContext db,
    TimeProvider clock,
    ILogger<PaymentNotificationService> logger)
{
    private static readonly Dictionary<string, ParkingOrderStatus> OrderStatuses = new()
    {
        ["SUCCEEDED"] = ParkingOrderStatus.PAID,
        ["FAILED"] = ParkingOrderStatus.PAYMENT_FAILED,
        ["ERROR"] = ParkingOrderStatus.PAYMENT_ERROR,
        ["EXPIRED"] = ParkingOrderStatus.EXPIRED,
    };

    public async Task ProcessAsync(PspNotificationRequest notification, CancellationToken ct)
    {
        if (!OrderStatuses.TryGetValue(notification.Status, out var orderStatus))
            throw new DomainException(StatusCodes.Status400BadRequest, "VALIDATION_FAILED",
                $"Unsupported notification status '{notification.Status}'.");

        var order = await db.ParkingOrders.Include(x => x.Payment)
                        .SingleOrDefaultAsync(x => x.MerchantOrderId == notification.MerchantOrderId, ct)
                    ?? throw new DomainException(StatusCodes.Status404NotFound, "NOT_FOUND",
                        "Parking order not found.");

        if (order.Payment is not { } payment || payment.PspTransactionId != notification.TransactionId)
            throw new DomainException(StatusCodes.Status400BadRequest, "ORDER_MISMATCH",
                "Transaction does not belong to the parking order.");

        if (await db.ProcessedNotifications.AnyAsync(x => x.PspTransactionId == notification.TransactionId, ct))
            return;

        if (orderStatus == ParkingOrderStatus.PAID)
        {
            if (notification.Amount != order.Amount)
                throw Mismatch("AMOUNT_MISMATCH", "Amount does not match the parking order.", notification);
            if (!string.Equals(notification.Currency, order.Currency, StringComparison.Ordinal))
                throw Mismatch("CURRENCY_MISMATCH", "Currency does not match the parking order.", notification);
        }

        var now = clock.GetUtcNow();
        order.TransitionTo(orderStatus, now);

        payment.Status = notification.Status;
        payment.PaymentMethod = notification.PaymentMethod;
        payment.GlobalTransactionId = notification.GlobalTransactionId;
        payment.UpdatedAt = now;

        if (orderStatus == ParkingOrderStatus.PAID)
        {
            db.ParkingSessions.Add(new ParkingSession
            {
                Id = Guid.NewGuid(),
                ParkingOrderId = order.Id,
                UserId = order.UserId,
                VehicleId = order.VehicleId,
                ParkingZoneId = order.ParkingZoneId,
                StartsAt = now,
                ExpiresAt = now.AddMinutes(order.DurationMinutes),
                CreatedAt = now,
            });
        }

        db.ProcessedNotifications.Add(new ProcessedNotification
        {
            Id = Guid.NewGuid(),
            PspTransactionId = notification.TransactionId,
            Status = notification.Status,
            ReceivedAt = now,
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: ProcessedNotificationConfiguration.TransactionIndex or ParkingSessionConfiguration.OrderIndex
        })
        {
            logger.LogInformation("Notification for transaction {TransactionId} was already processed",
                notification.TransactionId);
            return;
        }

        logger.LogInformation("Parking order {MerchantOrderId} is now {Status}",
            order.MerchantOrderId, order.Status);
    }

    private DomainException Mismatch(string code, string message, PspNotificationRequest notification)
    {
        logger.LogWarning("{Code} for order {MerchantOrderId}: received {Amount} {Currency}",
            code, notification.MerchantOrderId, notification.Amount, notification.Currency);
        return new DomainException(StatusCodes.Status400BadRequest, code, message);
    }
}
