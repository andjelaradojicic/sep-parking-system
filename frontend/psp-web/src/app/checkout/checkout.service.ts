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
}
