namespace Bank.Api.Accounts;

public sealed class BankMerchant
{
    public Guid Id { get; init; }
    public required string BankMerchantId { get; init; }
    public Guid AccountId { get; init; }
    public required string Name { get; init; }
}
