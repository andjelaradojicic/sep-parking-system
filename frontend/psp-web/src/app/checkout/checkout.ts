import { Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Checkout, CheckoutService } from './checkout.service';

const POLL_INTERVAL_MS = 3000;

@Component({
  selector: 'app-checkout',
  imports: [CurrencyPipe],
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
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.status === 410
          ? 'This payment has expired. Please start the purchase again.'
          : e.status === 404
            ? 'This payment does not exist.'
            : 'The payment could not be loaded. Please try again later.')
    });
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
