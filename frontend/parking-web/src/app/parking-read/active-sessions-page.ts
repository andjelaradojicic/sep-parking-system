import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize, interval, map } from 'rxjs';
import { ActiveParkingSession, ParkingDataService } from '../parking-data.service';
import { formatParkingTime } from './parking-format';

@Component({
  imports: [RouterLink],
  templateUrl: './active-sessions-page.html',
  styleUrl: './parking-read.scss'
})
export class ActiveSessionsPage {
  private readonly api = inject(ParkingDataService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snapshot = signal({ sessions: [] as ActiveParkingSession[], requestedAt: performance.now() });
  private readonly now = toSignal(interval(1000).pipe(map(() => performance.now())), {
    initialValue: performance.now()
  });
  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly formatTime = formatParkingTime;
  protected readonly sessions = computed(() => {
    const { sessions, requestedAt } = this.snapshot();
    const elapsed = Math.max(0, Math.floor((this.now() - requestedAt) / 1000));
    return sessions.map(session => ({ ...session, left: session.remainingSeconds - elapsed }))
      .filter(session => session.left > 0);
  });

  constructor() { this.load(); }

  protected load(): void {
    if (this.loading()) return;
    this.loading.set(true);
    this.failed.set(false);
    const requestedAt = performance.now();
    this.api.getActiveSessions().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      // Don't add slow response time to the remaining parking time.
      next: sessions => this.snapshot.set({ sessions, requestedAt }),
      error: () => this.failed.set(true)
    });
  }

  protected countdown(seconds: number): string {
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const remainder = seconds % 60;
    return `${hours ? hours + ':' : ''}${String(minutes).padStart(2, '0')}:${String(remainder).padStart(2, '0')}`;
  }
}
