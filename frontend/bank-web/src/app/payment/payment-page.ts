import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { catchError, distinctUntilChanged, finalize, interval, map, of, skip, switchMap, takeUntil, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { CardScheme, detectScheme, isExpiryValid, isLuhnValid } from './card-validation';

interface PaymentForm {
  paymentId: string;
  merchantName: string;
  amountDecimal: string;
  currency: string;
  acceptedSchemes: CardScheme[];
  expiresAt: string;
}

interface CardPaymentResult {
  status: string;
  message: string;
  redirectUrl: string;
}

const schemes: Record<CardScheme, string> = {
  VISA: 'Visa',
  MASTERCARD: 'Mastercard',
  DINACARD: 'DinaCard'
};

@Component({
  imports: [ReactiveFormsModule],
  templateUrl: './payment-page.html',
  styleUrl: './payment-page.scss'
})
export class PaymentPage {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly payment = signal<PaymentForm | null>(null);
  protected readonly state = signal<'loading' | 'ready' | 'expired' | 'used' | 'unavailable'>('loading');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    pan: '', expiry: '', securityCode: '', cardHolderName: ''
  });
  protected readonly pending = signal(false);
  protected readonly submitError = signal('');
  protected readonly names = schemes;
  private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.getRawValue() });
  private readonly now = toSignal(interval(1000).pipe(map(() => Date.now())), { initialValue: Date.now() });
  protected readonly scheme = computed(() => detectScheme((this.values().pan ?? '').replaceAll(' ', '')));
  protected readonly remaining = computed(() => {
    const expiresAt = this.payment()?.expiresAt;
    return expiresAt ? Math.max(0, Math.ceil((Date.parse(expiresAt) - this.now()) / 1000)) : 0;
  });
  protected readonly countdown = computed(() =>
    `${Math.floor(this.remaining() / 60)}:${String(this.remaining() % 60).padStart(2, '0')}`);
  protected readonly formattedAmount = computed(() => {
    const payment = this.payment();
    if (!payment) return '';
    const [whole, fraction] = payment.amountDecimal.split('.');
    return new Intl.NumberFormat('sr-Latn-RS', {
      style: 'currency', currency: payment.currency, currencyDisplay: 'code',
      minimumFractionDigits: 2, maximumFractionDigits: 2
    }).formatToParts(BigInt(whole))
      .map(part => part.type === 'fraction' ? fraction : part.value)
      .join('');
  });
  protected readonly errors = computed(() => {
    const { pan = '', expiry = '', securityCode = '', cardHolderName = '' } = this.values();
    const detected = this.scheme();
    const length = cardHolderName.trim().length;
    return {
      pan: !isLuhnValid(pan.replaceAll(' ', '')) || !detected || !this.payment()?.acceptedSchemes.includes(detected),
      expiry: !isExpiryValid(expiry, new Date(this.now())),
      securityCode: !/^[0-9]{3}$/.test(securityCode),
      cardHolderName: length < 2 || length > 26 || /[\u0000-\u001f\u007f-\u009f]/u.test(cardHolderName.trim())
    };
  });
  protected readonly valid = computed(() => !Object.values(this.errors()).some(Boolean));

  constructor() {
    effect(() => {
      if (this.state() === 'ready' && this.remaining() === 0 && !this.pending()) {
        this.form.reset();
        this.state.set('expired');
      }
    });

    this.route.paramMap.pipe(
      map(params => params.get('paymentId') ?? ''),
      distinctUntilChanged(),
      tap(() => {
        this.state.set('loading');
        this.payment.set(null);
        this.submitError.set('');
        this.form.reset();
      }),
      switchMap(id => this.http.get<PaymentForm>(`${environment.apiUrl}/api/payment-requests/${encodeURIComponent(id)}`).pipe(
        catchError((error: HttpErrorResponse) => {
          const code = error.error?.code;
          this.state.set(code === 'PAYMENT_URL_EXPIRED' ? 'expired'
            : code === 'PAYMENT_ATTEMPT_USED' ? 'used' : 'unavailable');
          return of(null);
        })
      )),
      takeUntilDestroyed()
    ).subscribe(response => {
      if (response) {
        this.payment.set(response);
        this.state.set('ready');
      }
    });
  }

  protected mask(field: 'pan' | 'expiry', event: Event): void {
    const input = event.target as HTMLInputElement;
    let value = input.value;
    if (field === 'pan') {
      const digits = value.replaceAll(' ', '');
      if (/^[0-9]*$/.test(digits)) value = digits.match(/.{1,4}/g)?.join(' ') ?? '';
    } else if (/^[0-9]{3,4}$/.test(value)) {
      value = `${value.slice(0, 2)}/${value.slice(2)}`;
    }
    input.value = value;
    this.form.controls[field].setValue(value);
  }

  protected pay(): void {
    if (this.pending()) return;
    this.submitError.set('');
    this.form.markAllAsTouched();
    const payment = this.payment();
    if (!payment || !this.valid() || Date.parse(payment.expiresAt) <= Date.now()) return;

    this.pending.set(true);
    const { pan, securityCode, expiry, cardHolderName } = this.form.getRawValue();
    this.http.post<CardPaymentResult>(
      `${environment.apiUrl}/api/payment-requests/${encodeURIComponent(payment.paymentId)}/pay`,
      { pan: pan.replaceAll(' ', ''), securityCode, expiry, cardHolderName: cardHolderName.trim() }
    ).pipe(
      takeUntil(this.route.paramMap.pipe(skip(1))),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.pending.set(false))
    ).subscribe({
      next: result => {
        this.form.reset();
        location.assign(result.redirectUrl);
      },
      error: (error: HttpErrorResponse) => {
        const code = error.error?.code;
        if (code === 'PAYMENT_URL_EXPIRED' || code === 'PAYMENT_ATTEMPT_USED') {
          this.form.reset();
          this.state.set(code === 'PAYMENT_URL_EXPIRED' ? 'expired' : 'used');
        } else {
          if (error.status !== 400) this.form.controls.securityCode.reset();
          this.submitError.set(error.status === 400
            ? 'Podaci kartice nisu ispravni. Proveri unos.'
            : 'Banka nije vratila rezultat. Ako ponoviš zahtev, isti link ne može izvršiti drugo plaćanje.');
        }
      }
    });
  }
}
