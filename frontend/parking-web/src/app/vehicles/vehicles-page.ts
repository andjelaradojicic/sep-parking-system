import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ParkingDataService, Vehicle } from '../parking-data.service';

@Component({
  imports: [ReactiveFormsModule],
  templateUrl: './vehicles-page.html',
  styleUrl: './vehicles-page.scss'
})
export class VehiclesPage implements OnInit {
  private readonly parking = inject(ParkingDataService);
  protected readonly vehicles = signal<Vehicle[]>([]);
  protected readonly loaded = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    registrationNumber: ['', [Validators.required, Validators.maxLength(100)]]
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.error.set('');
    this.busy.set(true);
    this.parking.listVehicles().pipe(finalize(() => this.busy.set(false))).subscribe({
      next: vehicles => {
        this.vehicles.set(vehicles);
        this.loaded.set(true);
      },
      error: () => this.error.set('Vozila trenutno nisu dostupna.')
    });
  }

  protected add(): void {
    const number = this.form.controls.registrationNumber.value.trim();
    if (this.busy()) return;
    if (!number || this.form.invalid) {
      this.error.set('Unesi registarsku oznaku.');
      return;
    }

    this.error.set('');
    this.busy.set(true);
    this.parking.addVehicle(number).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: vehicle => {
        this.vehicles.update(items => [...items, vehicle].sort(
          (a, b) => a.registrationNumber.localeCompare(b.registrationNumber, 'sr-Latn')
        ));
        this.form.reset();
      },
      error: (error: HttpErrorResponse) => {
        this.error.set(error.status === 409 ? 'Vozilo sa ovom oznakom već postoji.'
          : error.status === 400 ? 'Unesi do 20 slova, cifara ili crtica; razmaci se ne računaju.'
          : 'Vozilo nije dodato. Pokušaj ponovo.');
      }
    });
  }

  protected remove(vehicle: Vehicle): void {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    this.parking.deleteVehicle(vehicle.id).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => this.vehicles.update(items => items.filter(item => item.id !== vehicle.id)),
      error: (error: HttpErrorResponse) => {
        if (error.status === 404) {
          this.vehicles.update(items => items.filter(item => item.id !== vehicle.id));
        } else {
          this.error.set(error.error?.code === 'VEHICLE_HAS_ORDERS'
            ? 'Vozilo vezano za parking nalog ne može se obrisati.'
            : 'Vozilo nije obrisano. Pokušaj ponovo.');
        }
      }
    });
  }
}
