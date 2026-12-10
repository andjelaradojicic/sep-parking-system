namespace Sep.Shared.Ips;

public record IpsQrData
{
    public required string Account { get; init; }
    public required string RecipientName { get; init; }
    public required decimal AmountRsd { get; init; }
    public required string PaymentCode { get; init; }
    public string? Purpose { get; init; }
    public string? Reference { get; init; }
}

public record IpsQrError(string Code, string Message);

public record IpsQrParseResult(IpsQrData? Data, IReadOnlyList<IpsQrError> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
