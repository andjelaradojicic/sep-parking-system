using Sep.Shared.Errors;

namespace Psp.Api.Payments;

public class PaymentMethodProviderRegistry(IEnumerable<IPaymentMethodProvider> providers)
{
    private readonly Dictionary<string, IPaymentMethodProvider> byCode =
        providers.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

    public IPaymentMethodProvider Get(string code) =>
        byCode.TryGetValue(code, out var provider)
            ? provider
            : throw new DomainException(409, "METHOD_NOT_ACTIVE", $"Payment method {code} is not supported.");
}
