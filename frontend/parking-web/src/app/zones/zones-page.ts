import { Component, inject, OnInit, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { ParkingDataService, ParkingZone } from '../parking-data.service';

@Component({
  templateUrl: './zones-page.html',
  styleUrl: './zones-page.scss'
})
export class ZonesPage implements OnInit {
  private readonly parking = inject(ParkingDataService);
  protected readonly zones = signal<ParkingZone[]>([]);
  protected readonly loading = signal(true);
  protected readonly unavailable = signal(false);
  protected readonly amount = new Intl.NumberFormat('sr-Latn-RS', { minimumFractionDigits: 2 });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.unavailable.set(false);
    this.parking.listZones().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: zones => this.zones.set(zones),
      error: () => this.unavailable.set(true)
    });
  }
}
