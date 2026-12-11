import { Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Checkout, CheckoutMethod, CheckoutService, QrCheckout } from './checkout.service';

const POLL_INTERVAL_MS = 3000;
const QR_METHOD = 'QR';
const CARD_METHOD = 'CARD';

@Component({
  selector: 'app-checkout',
  imports: [CurrencyPipe, DecimalPipe],
  templateUrl: './checkout.html',
  styleUrl: './checkout.scss'
})
export class CheckoutPage implements OnInit {
  readonly id = input.required<string>();

  private readonly checkoutService = inject(CheckoutService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly checkout = signal<Checkout | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly now = signal(Date.now());

  protected readonly qr = signal<QrCheckout | null>(null);
  protected readonly starting = signal<string | null>(null);
  protected readonly startError = signal<string | null>(null);
  protected readonly waitingForBank = computed(() => this.checkout()?.selectedMethod === CARD_METHOD);

  protected readonly secondsLeft = computed(() => {
    const checkout = this.checkout();
    if (!checkout) return 0;
    return Math.max(0, Math.floor((Date.parse(checkout.expiresAt) - this.now()) / 1000));
  });

  protected readonly timeLeft = computed(() => {
    const seconds = this.secondsLeft();
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  });

  ngOnInit() {
    this.checkoutService.get(this.id()).subscribe({
      next: checkout => {
        this.checkout.set(checkout);
        this.startTimers();
        if (checkout.selectedMethod === QR_METHOD) this.startQr();
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.status === 410
          ? 'This payment has expired. Please start the purchase again.'
          : e.status === 404
            ? 'This payment does not exist.'
            : 'The payment could not be loaded. Please try again later.')
    });
  }

  protected isEnabled(method: CheckoutMethod) {
    return method.code === QR_METHOD || method.code === CARD_METHOD;
  }

  protected choose(method: CheckoutMethod) {
    if (method.code === QR_METHOD) this.startQr();
    if (method.code === CARD_METHOD) this.startCard();
  }

  private startQr() {
    this.starting.set('Creating the QR code…');
    this.startError.set(null);
    this.checkoutService.startQr(this.id()).subscribe({
      next: qr => {
        this.qr.set(qr);
        this.starting.set(null);
      },
      error: (e: HttpErrorResponse) => {
        this.starting.set(null);
        this.startError.set(this.startErrorMessage(e, 'QR payment', 'The QR code could not be created.'));
      }
    });
  }

  private startCard() {
    this.starting.set('Redirecting to the bank…');
    this.startError.set(null);
    this.checkoutService.startCard(this.id()).subscribe({
      next: card => window.location.assign(card.paymentUrl),
      error: (e: HttpErrorResponse) => {
        this.starting.set(null);
        this.startError.set(this.startErrorMessage(e, 'Card payment', 'The card payment could not be started.'));
      }
    });
  }

  private startErrorMessage(e: HttpErrorResponse, method: string, fallback: string) {
    switch (e.error?.code) {
      case 'TRANSACTION_EXPIRED': return 'This payment has expired. Please start the purchase again.';
      case 'METHOD_LOCKED': return 'The payment was already started with another method.';
      case 'METHOD_NOT_ACTIVE': return `${method} is not available for this merchant.`;
      case 'UPSTREAM_UNAVAILABLE': return 'The bank is currently unavailable. Please try again in a moment.';
      default: return `${fallback} Please try again.`;
    }
  }

  private startTimers() {
    const clock = setInterval(() => this.now.set(Date.now()), 1000);
    const poll = setInterval(() => this.pollStatus(), POLL_INTERVAL_MS);
    this.destroyRef.onDestroy(() => {
      clearInterval(clock);
      clearInterval(poll);
    });
    this.pollStatus();
  }

  private pollStatus() {
    this.checkoutService.getStatus(this.id()).subscribe(status => {
      if (status.redirectUrl) window.location.href = status.redirectUrl;
    });
  }
}
