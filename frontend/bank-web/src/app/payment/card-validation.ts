export type CardScheme = 'VISA' | 'MASTERCARD' | 'DINACARD';

export function detectScheme(pan: string): CardScheme | null {
  if (pan.startsWith('4')) return 'VISA';
  if (pan.startsWith('9891')) return 'DINACARD';
  if (/^5[1-5]/.test(pan)) return 'MASTERCARD';
  const prefix = Number(pan.slice(0, 4));
  return pan.length >= 4 && prefix >= 2221 && prefix <= 2720 ? 'MASTERCARD' : null;
}

export function isLuhnValid(pan: string): boolean {
  if (!/^[0-9]{13,19}$/.test(pan)) return false;
  let total = 0;
  for (let offset = 0; offset < pan.length; offset++) {
    const digit = Number(pan[pan.length - 1 - offset]);
    const weighted = offset % 2 ? digit * 2 : digit;
    total += weighted > 9 ? weighted - 9 : weighted;
  }
  return total % 10 === 0;
}

export function isExpiryValid(expiry: string, today = new Date()): boolean {
  if (!/^(0[1-9]|1[0-2])\/[0-9]{2}$/.test(expiry)) return false;
  const [month, year] = expiry.split('/').map(Number);
  return (2000 + year) * 12 + month >= today.getUTCFullYear() * 12 + today.getUTCMonth() + 1;
}
