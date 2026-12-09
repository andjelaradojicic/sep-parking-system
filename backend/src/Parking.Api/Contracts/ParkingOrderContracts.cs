namespace Parking.Api.Contracts;

public sealed record CreateParkingOrderRequest(Guid ZoneId, Guid VehicleId, int DurationMinutes);

public sealed record CreateParkingOrderResponse(
    Guid OrderId, string MerchantOrderId, decimal Amount, string Currency, string CheckoutUrl);
