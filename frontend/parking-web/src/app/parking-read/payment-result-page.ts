import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, distinctUntilChanged, EMPTY, exhaustMap, finalize, map, of, startWith,
  Subject, switchMap, takeUntil, takeWhile, timer } from 'rxjs';
import { OrderResult, ParkingDataService } from '../parking-data.service';
import { formatParkingAmount, orderLabels, paymentMethodLabel } from './parking-format';

type ResultCheck =
  | { kind: 'result'; value: OrderResult }
  | { kind: 'not-found' | 'unavailable' };

@Component({
  imports: [RouterLink],
  templateUrl: './payment-result-page.html',
  styleUrl: './parking-read.scss'
})
export class PaymentResultPage {
  private readonly api = inject(ParkingDataService);
  private readonly retryRequests = new Subject<void>();
  protected readonly result = signal<OrderResult | null>(null);
  protected readonly issue = signal<'missing' | 'not-found' | 'unavailable' | null>(null);
  protected readonly checking = signal(false);
  protected readonly amount = formatParkingAmount;
  protected readonly method = paymentMethodLabel;
  protected readonly labels = orderLabels;
  protected readonly remoteHint = computed(() => {
    const order = this.result();
    if (order?.status !== 'PENDING_PAYMENT') return '';
    switch (order.pspStatus) {
      case 'SUCCEEDED': return 'PSP je prijavio uspeh. Parking još čeka potpisanu potvrdu; sesija nije aktivirana ovim prikazom.';
      case 'FAILED': return 'PSP je prijavio odbijanje. Čeka se potvrda Parking sistema.';
      case 'ERROR': return 'PSP je prijavio grešku. Čeka se potvrda Parking sistema.';
      case 'EXPIRED': return 'PSP je prijavio istek. Čeka se potvrda Parking sistema.';
      default: return 'Parking još nema konačnu potvrdu plaćanja.';
    }
  });

  constructor() {
    inject(ActivatedRoute).queryParamMap.pipe(
      map(params => params.get('orderId')?.trim() ?? ''),
      distinctUntilChanged(),
      switchMap(id => this.retryRequests.pipe(
        startWith(undefined),
        switchMap(() => this.watchOrder(id))
      )),
      takeUntilDestroyed()
    ).subscribe(check => {
      if (check.kind === 'result') {
        this.result.set(check.value);
        this.issue.set(null);
      } else {
        if (check.kind === 'not-found') this.result.set(null);
        this.issue.set(check.kind);
      }
    });
  }

  protected retry(): void { this.retryRequests.next(); }

  private watchOrder(orderId: string) {
    this.result.set(null);
    this.issue.set(null);
    if (!orderId || orderId.length > 64) {
      this.issue.set('missing');
      return EMPTY;
    }

    this.checking.set(true);
    return timer(0, 2500).pipe(
      exhaustMap(() => this.api.getOrderResult(orderId).pipe(
        map((value): ResultCheck => ({ kind: 'result', value })),
        catchError((error: HttpErrorResponse) => of<ResultCheck>({
          kind: error.status === 404 ? 'not-found' : 'unavailable'
        }))
      )),
      takeWhile(check => check.kind !== 'not-found' &&
        (check.kind !== 'result' || check.value.status === 'PENDING_PAYMENT'), true),
      takeUntil(timer(45_000)),
      finalize(() => this.checking.set(false))
    );
  }
}
