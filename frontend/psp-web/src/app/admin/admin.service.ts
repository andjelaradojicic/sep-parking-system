import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';

export interface PaymentMethod {
  code: string;
  name: string;
  isAvailable: boolean;
}

export interface MerchantPaymentMethod {
  code: string;
  name: string;
  isActive: boolean;
}

export interface MerchantSummary {
  merchantId: string;
  name: string;
  email: string;
  isActive: boolean;
  mustChangePassword: boolean;
  createdAt: string;
  paymentMethods: MerchantPaymentMethod[];
}

export interface CreatedMerchant {
  merchantId: string;
  initialPassword: string;
  apiKey: string;
  notificationSecret: string;
}

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin`;

  merchants() {
    return this.http.get<MerchantSummary[]>(`${this.baseUrl}/merchants`);
  }

  paymentMethods() {
    return this.http.get<PaymentMethod[]>(`${this.baseUrl}/payment-methods`);
  }

  createMerchant(name: string, email: string, paymentMethodCodes: string[]) {
    return this.http.post<CreatedMerchant>(`${this.baseUrl}/merchants`, { name, email, paymentMethodCodes });
  }

  updateSubscription(merchantId: string, codes: string[]) {
    return this.http.put<MerchantSummary>(`${this.baseUrl}/merchants/${merchantId}/payment-methods`, { codes });
  }
}
