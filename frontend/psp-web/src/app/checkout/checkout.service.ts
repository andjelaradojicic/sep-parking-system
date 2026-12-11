import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';

export interface CheckoutMethod {
  code: string;
  name: string;
}

export interface Checkout {
  transactionId: string;
  merchantName: string;
  amount: number;
  currency: string;
  description: string | null;
  status: string;
  selectedMethod: string | null;
  availableMethods: CheckoutMethod[];
  expiresAt: string;
}

export interface CheckoutStatus {
  status: string;
  redirectUrl: string | null;
}

export interface QrCheckout {
  payload: string;
  qrImagePngBase64: string;
  recipientName: string;
  recipientAccount: string;
  originalAmount: number;
  originalCurrency: string;
  exchangeRate: number;
  amountRsd: number;
  expiresAt: string;
}

export interface CardCheckout {
  paymentUrl: string;
}

@Injectable({ providedIn: 'root' })
export class CheckoutService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/checkout`;

  get(transactionId: string) {
    return this.http.get<Checkout>(`${this.baseUrl}/${transactionId}`);
  }

  getStatus(transactionId: string) {
    return this.http.get<CheckoutStatus>(`${this.baseUrl}/${transactionId}/status`);
  }

  startCard(transactionId: string) {
    return this.http.post<CardCheckout>(`${this.baseUrl}/${transactionId}/card`, null);
  }

  startQr(transactionId: string) {
    return this.http.post<QrCheckout>(`${this.baseUrl}/${transactionId}/qr`, null);
  }
}
