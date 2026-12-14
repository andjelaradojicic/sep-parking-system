namespace Bank.Api.Accounts;

public enum AccountMovementType { RESERVATION, DEBIT, CREDIT }

public sealed class AccountMovement
{
    public Guid Id { get; init; }
    public Guid AccountId { get; init; }
    public decimal Amount { get; init; }
    public AccountMovementType Type { get; init; }
    public required string GlobalTransactionId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
