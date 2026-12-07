import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { MerchantPaymentMethod } from '../admin/admin.service';

export interface MerchantProfile {
  merchantId: string;
  name: string;
  email: string;
  successUrl: string;
  failedUrl: string;
  errorUrl: string;
  notificationUrl: string | null;
}

export type MerchantUrls = Pick<MerchantProfile, 'successUrl' | 'failedUrl' | 'errorUrl' | 'notificationUrl'>;

@Injectable({ providedIn: 'root' })
export class MerchantService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/merchant/me`;

  profile() {
    return this.http.get<MerchantProfile>(this.baseUrl);
  }

  updateUrls(urls: MerchantUrls) {
    return this.http.put<MerchantProfile>(`${this.baseUrl}/urls`, urls);
  }

  paymentMethods() {
    return this.http.get<MerchantPaymentMethod[]>(`${this.baseUrl}/payment-methods`);
  }

  setPaymentMethodActive(code: string, isActive: boolean) {
    return this.http.put<MerchantPaymentMethod>(`${this.baseUrl}/payment-methods/${code}`, { isActive });
  }
}
