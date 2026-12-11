namespace Bank.Api.Cards;

public enum CardScheme
{
    VISA,
    MASTERCARD,
    DINACARD
}

public sealed class Card
{
    public Guid Id { get; init; }
    public Guid AccountId { get; init; }
    public required string PanHash { get; init; }
    public required string CvvHash { get; init; }
    public required string PanLast4 { get; init; }
    public CardScheme Scheme { get; init; }
    public short ExpiryMonth { get; init; }
    public short ExpiryYear { get; init; }
    public required string HolderName { get; init; }
}
