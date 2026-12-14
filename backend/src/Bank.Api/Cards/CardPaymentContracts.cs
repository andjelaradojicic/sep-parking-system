namespace Bank.Api.Cards;

/// <summary>Card details sent to the simulated bank. The amount is never accepted from the form.</summary>
public sealed class CardPaymentInput
{
    public string? Pan { get; init; }
    public string? SecurityCode { get; init; }
    public string? CardHolderName { get; init; }
    public string? Expiry { get; init; }
}

/// <summary>Final bank decision and the return link registered by the PSP.</summary>
public sealed record CardPaymentResponse(string Status, string Message, string RedirectUrl);
