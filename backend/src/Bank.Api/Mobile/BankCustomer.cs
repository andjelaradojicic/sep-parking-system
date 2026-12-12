namespace Bank.Api.Mobile;

public sealed class BankCustomer
{
    public Guid Id { get; init; }
    public required string Username { get; init; }
    public required string PasswordHash { get; set; }
    public required string FullName { get; init; }
}
