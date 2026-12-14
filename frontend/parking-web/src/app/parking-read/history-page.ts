import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ParkingDataService, ParkingHistory } from '../parking-data.service';
import { formatParkingAmount, formatParkingTime, orderLabels, paymentMethodLabel } from './parking-format';

@Component({
  imports: [RouterLink],
  templateUrl: './history-page.html',
  styleUrl: './parking-read.scss'
})
export class HistoryPage {
  private readonly api = inject(ParkingDataService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly history = signal<ParkingHistory | null>(null);
  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly time = formatParkingTime;
  protected readonly amount = formatParkingAmount;
  protected readonly method = paymentMethodLabel;
  protected readonly labels = orderLabels;

  constructor() { this.load(1); }

  protected load(page: number): void {
    if (this.loading() || page < 1) return;
    this.loading.set(true);
    this.failed.set(false);
    this.api.getHistory(page).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: history => this.history.set(history),
      error: () => this.failed.set(true)
    });
  }
}
