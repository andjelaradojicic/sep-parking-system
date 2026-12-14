namespace Parking.Api.Contracts;

/// <summary>Local order state and, when available, the separately observed PSP state.</summary>
public sealed record ParkingOrderStatusResponse(
    string MerchantOrderId, string Status, string? PspStatus, string? PaymentMethod,
    decimal Amount, string AmountDecimal, string Currency);

/// <summary>A currently active parking session with its remaining server-calculated time.</summary>
public sealed record ActiveParkingSessionResponse(
    Guid Id, string MerchantOrderId, string ZoneName, string RegistrationNumber,
    DateTimeOffset StartsAt, DateTimeOffset ExpiresAt, long RemainingSeconds);

/// <summary>An order and its recorded payment information in the user's history.</summary>
public sealed record ParkingHistoryItem(
    string MerchantOrderId, string ZoneName, string RegistrationNumber, int DurationMinutes,
    decimal Amount, string AmountDecimal, string Currency, string Status,
    string? PaymentStatus, string? PaymentMethod, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>A page of the user's parking orders, ordered newest first.</summary>
public sealed record ParkingHistoryResponse(ParkingHistoryItem[] Items, int Page, bool HasMore);
