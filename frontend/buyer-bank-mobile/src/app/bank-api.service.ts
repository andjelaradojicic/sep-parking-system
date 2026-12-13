import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../environments/environment';

export interface Account {
  accountNumber: string;
  ownerName: string;
  currency: string;
  balance: number;
  available: number;
}

export interface QrPreview {
  recipientName: string;
  recipientAccount: string;
  amount: number;
  currency: string;
  paymentCode: string;
  purpose: string | null;
  reference: string;
  alreadyPaid: boolean;
}

export interface QrPayResult {
  status: 'APPROVED' | 'DECLINED' | 'REJECTED_BY_USER';
  globalTransactionId: string | null;
  newBalance: number;
}

@Injectable({ providedIn: 'root' })
export class BankApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/mobile`;

  getAccount(): Observable<Account> {
    return this.http.get<Account>(`${this.url}/accounts/me`);
  }

  preview(payload: string): Observable<QrPreview> {
    return this.http.post<QrPreview>(`${this.url}/qr/preview`, { payload });
  }

  pay(payload: string, confirm: boolean): Observable<QrPayResult> {
    return this.http.post<QrPayResult>(`${this.url}/qr/pay`, { payload, confirm });
  }
}
