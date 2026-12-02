namespace Sep.Shared.Security;

public sealed class HmacSigningHandler(Func<HttpRequestMessage, string> secretFor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(ct);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signature = HmacSignature.Compute(
            secretFor(request), timestamp, request.Method.Method, request.RequestUri!.PathAndQuery, body);

        request.Headers.Remove(HmacSignature.TimestampHeader);
        request.Headers.Remove(HmacSignature.SignatureHeader);
        request.Headers.Add(HmacSignature.TimestampHeader, timestamp.ToString());
        request.Headers.Add(HmacSignature.SignatureHeader, signature);

        return await base.SendAsync(request, ct);
    }
}
