export function paymentReturnUrl(value: string | null): string | null {
  if (!value) return null;
  const separator = value.indexOf('?');
  if (separator < 0) return null;
  const path = value.slice(0, separator);
  if (!/^\/payment\/(success|failed|error|result)$/.test(path)) return null;

  const query = value.slice(separator + 1).split('#', 1)[0];
  const orderId = new URLSearchParams(query).get('orderId')?.trim();
  return orderId && orderId.length <= 64 ? `${path}?${new URLSearchParams({ orderId })}` : null;
}
