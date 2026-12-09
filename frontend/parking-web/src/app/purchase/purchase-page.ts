import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { ParkingDataService, ParkingOrderRequest, ParkingQuote, ParkingZone, Vehicle } from '../parking-data.service';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './purchase-page.html',
  styleUrl: './purchase-page.scss'
})
export class PurchasePage implements OnInit {
  private readonly parking = inject(ParkingDataService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly zones = signal<ParkingZone[]>([]);
  protected readonly vehicles = signal<Vehicle[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadFailed = signal(false);
  protected readonly busy = signal(false);
  protected readonly sendingOrder = signal(false);
  protected readonly error = signal('');
  protected readonly result = signal<ParkingQuote | null>(null);
  protected readonly money = new Intl.NumberFormat('sr-Latn-RS', { minimumFractionDigits: 2 });

  protected readonly form = inject(FormBuilder).nonNullable.group({
    zoneId: ['', Validators.required],
    vehicleId: ['', Validators.required],
    durationMinutes: new FormControl<number | null>(null, Validators.required)
  });
  protected readonly availableZones = this.zones.asReadonly();
  private readonly zoneId = toSignal(this.form.controls.zoneId.valueChanges, { initialValue: '' });
  protected readonly zone = computed(() => this.zones().find(zone => zone.id === this.zoneId()));

  ngOnInit(): void {
    this.form.controls.zoneId.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.form.controls.durationMinutes.setValue(this.zone()?.minDurationMinutes ?? null);
    });
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.result.set(null);
      this.error.set('');
    });
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadFailed.set(false);
    forkJoin({ zones: this.parking.listZones(), vehicles: this.parking.listVehicles() })
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
      .subscribe({
        next: ({ zones, vehicles }) => {
          this.zones.set(zones);
          this.vehicles.set(vehicles);
        },
        error: () => this.loadFailed.set(true)
      });
  }

  protected requestQuote(): void {
    if (this.busy() || this.sendingOrder()) return;

    const { zoneId, durationMinutes } = this.form.getRawValue();
    this.result.set(null);
    this.error.set('');
    if (this.form.invalid || durationMinutes === null || !Number.isInteger(durationMinutes)) {
      this.error.set('Izaberi zonu i vozilo i unesi važeće trajanje u minutima.');
      return;
    }

    this.busy.set(true);
    this.parking.quote(zoneId, durationMinutes)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(false)))
      .subscribe({
        next: quote => this.result.set(quote),
        error: (response: HttpErrorResponse) => this.error.set(
          response.error?.code === 'ZONE_RULE_VIOLATION' && typeof response.error.title === 'string'
            ? response.error.title
            : 'Cena trenutno nije dostupna. Pokušaj ponovo.'
        )
      });
  }

  protected startPayment(): void {
    if (!this.result() || this.busy() || this.sendingOrder()) return;

    const { zoneId, vehicleId, durationMinutes } = this.form.getRawValue();
    if (this.form.invalid || durationMinutes === null || !Number.isInteger(durationMinutes)) return;

    const request: ParkingOrderRequest = { zoneId, vehicleId, durationMinutes };
    const slot = `parking-web.order:${zoneId}:${vehicleId}:${durationMinutes}`;
    const key = sessionStorage.getItem(slot) ?? crypto.randomUUID();
    sessionStorage.setItem(slot, key);

    this.error.set('');
    this.sendingOrder.set(true);
    this.parking.createOrder(request, key)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.sendingOrder.set(false)))
      .subscribe({
        next: order => {
          sessionStorage.removeItem(slot);
          window.location.assign(order.checkoutUrl);
        },
        error: (response: HttpErrorResponse) => {
          if (response.error?.code === 'ZONE_RULE_VIOLATION') this.result.set(null);
          this.error.set(typeof response.error?.title === 'string' && response.error?.code
            ? response.error.title
            : 'Preusmeravanje na plaćanje nije uspelo. Pokušaj ponovo.');
        }
      });
  }
}
