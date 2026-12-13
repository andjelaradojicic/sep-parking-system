import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CapacitorBarcodeScanner, CapacitorBarcodeScannerTypeHint } from '@capacitor/barcode-scanner';
import {
  IonBackButton,
  IonButton,
  IonButtons,
  IonContent,
  IonHeader,
  IonItem,
  IonLabel,
  IonList,
  IonText,
  IonTextarea,
  IonTitle,
  IonToolbar,
} from '@ionic/angular';
import { Observable } from 'rxjs';

import { apiErrorMessage } from '../api-error';
import { BankApiService, QrPayResult, QrPreview } from '../bank-api.service';

@Component({
  selector: 'app-pay-page',
  imports: [
    DecimalPipe,
    FormsModule,
    RouterLink,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonBackButton,
    IonContent,
    IonButton,
    IonTextarea,
    IonList,
    IonItem,
    IonLabel,
    IonText,
  ],
  template: `
    <ion-header>
      <ion-toolbar color="primary">
        <ion-buttons slot="start"><ion-back-button defaultHref="/home" /></ion-buttons>
        <ion-title>IPS QR payment</ion-title>
      </ion-toolbar>
    </ion-header>
    <ion-content class="ion-padding">
      @if (result(); as r) {
        <h2>{{ resultTitle(r) }}</h2>
        @if (r.status === 'APPROVED') {
          <p>Transaction: {{ r.globalTransactionId }}</p>
        }
        <p>Balance: {{ r.newBalance | number: '1.2-2' }} RSD</p>
        <ion-button expand="block" routerLink="/home">Back to account</ion-button>
      } @else if (preview(); as p) {
        <ion-list>
          <ion-item><ion-label><p>Recipient</p><h2>{{ p.recipientName }}</h2></ion-label></ion-item>
          <ion-item><ion-label><p>Account</p><h2>{{ p.recipientAccount }}</h2></ion-label></ion-item>
          <ion-item><ion-label><p>Amount</p><h2>{{ p.amount | number: '1.2-2' }} {{ p.currency }}</h2></ion-label></ion-item>
          <ion-item><ion-label><p>Purpose</p><h2>{{ p.purpose ?? '-' }}</h2></ion-label></ion-item>
          <ion-item><ion-label><p>Payment code / reference</p><h2>{{ p.paymentCode }} / {{ p.reference }}</h2></ion-label></ion-item>
        </ion-list>
        @if (p.alreadyPaid) {
          <ion-text color="warning"><p>This QR code has already been processed.</p></ion-text>
          <ion-button expand="block" fill="outline" (click)="reset()">Scan another code</ion-button>
        } @else {
          <ion-button expand="block" [disabled]="busy()" (click)="pay(true)">Pay</ion-button>
          <ion-button expand="block" color="medium" fill="outline" [disabled]="busy()" (click)="pay(false)">Reject</ion-button>
        }
      } @else {
        <ion-button expand="block" [disabled]="busy()" (click)="scan()">Scan QR code</ion-button>
        <p>Or paste the payload from the checkout page:</p>
        <ion-textarea [(ngModel)]="payload" [autoGrow]="true" fill="outline" placeholder="K:PR|V:01|C:1|R:…" />
        <ion-button expand="block" fill="outline" [disabled]="busy() || !payload.trim()" (click)="check(payload)">Check payload</ion-button>
      }
      @if (error()) {
        <ion-text color="danger"><p>{{ error() }}</p></ion-text>
      }
    </ion-content>
  `,
})
export class PayPage {
  private readonly api = inject(BankApiService);

  protected payload = '';
  protected readonly preview = signal<QrPreview | null>(null);
  protected readonly result = signal<QrPayResult | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  private scannedPayload = '';

  protected async scan(): Promise<void> {
    this.error.set('');
    try {
      const scan = await CapacitorBarcodeScanner.scanBarcode({ hint: CapacitorBarcodeScannerTypeHint.QR_CODE });
      if (scan.ScanResult) this.check(scan.ScanResult);
    } catch {
      this.error.set('Camera scan is not available. Paste the payload instead.');
    }
  }

  protected check(payload: string): void {
    this.run(this.api.preview(payload.trim()), (preview) => {
      this.scannedPayload = payload.trim();
      this.preview.set(preview);
    });
  }

  protected pay(confirm: boolean): void {
    this.run(this.api.pay(this.scannedPayload, confirm), (result) => this.result.set(result));
  }

  protected reset(): void {
    this.preview.set(null);
    this.payload = '';
    this.error.set('');
  }

  protected resultTitle(result: QrPayResult): string {
    return {
      APPROVED: 'Payment successful',
      DECLINED: 'Payment declined: insufficient funds',
      REJECTED_BY_USER: 'Payment rejected',
    }[result.status];
  }

  private run<T>(request: Observable<T>, onSuccess: (value: T) => void): void {
    this.busy.set(true);
    this.error.set('');
    request.subscribe({
      next: (value) => {
        this.busy.set(false);
        onSuccess(value);
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(apiErrorMessage(err));
      },
    });
  }
}
