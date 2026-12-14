import { OrderStatus } from '../parking-data.service';

export const orderLabels: Record<OrderStatus, string> = {
  PENDING_PAYMENT: 'Čeka se potvrda plaćanja',
  PAID: 'Plaćeno',
  PAYMENT_FAILED: 'Plaćanje odbijeno',
  PAYMENT_ERROR: 'Greška pri plaćanju',
  EXPIRED: 'Rok za plaćanje je istekao'
};

const localTime = new Intl.DateTimeFormat('sr-Latn-RS', {
  dateStyle: 'medium', timeStyle: 'short', timeZone: 'Europe/Belgrade'
});

export function formatParkingTime(value: string): string {
  return localTime.format(new Date(value));
}

export function formatParkingAmount(amount: string, currency: string): string {
  const [whole, fraction] = amount.split('.');
  return new Intl.NumberFormat('sr-Latn-RS', {
    style: 'currency', currency, currencyDisplay: 'code',
    minimumFractionDigits: 2, maximumFractionDigits: 2
  }).formatToParts(BigInt(whole))
    .map(part => part.type === 'fraction' ? fraction : part.value)
    .join('');
}

export function paymentMethodLabel(method: string | null): string {
  switch (method) {
    case 'CARD': return 'Platna kartica';
    case 'QR': return 'IPS QR';
    default: return method ?? '—';
  }
}
