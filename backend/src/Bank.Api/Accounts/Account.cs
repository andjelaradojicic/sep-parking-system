namespace Bank.Api.Accounts;

public sealed class Account
{
    public Guid Id { get; init; }
    public required string AccountNumber { get; init; }
    public required string OwnerName { get; init; }
    public Guid? OwnerCustomerId { get; set; }
    public string Currency { get; init; } = "RSD";
    public decimal Balance { get; set; }
    public decimal ReservedAmount { get; set; }
    public uint RowVersion { get; private set; }
}
