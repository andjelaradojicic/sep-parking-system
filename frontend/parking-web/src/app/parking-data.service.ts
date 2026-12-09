import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../environments/environment';

export interface Vehicle {
  id: string;
  registrationNumber: string;
}

export interface ParkingZone {
  id: string;
  name: string;
  description: string;
  pricePerHour: number;
  currency: string;
  minDurationMinutes: number;
  maxDurationMinutes: number;
  durationStepMinutes: number;
  billingStartTime: string;
  billingEndTime: string;
}

export interface ParkingQuote {
  amount: number;
  currency: string;
}

@Injectable({ providedIn: 'root' })
export class ParkingDataService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/api`;

  listZones() {
    return this.http.get<ParkingZone[]>(`${this.api}/zones`);
  }

  quote(zoneId: string, durationMinutes: number) {
    return this.http.post<ParkingQuote>(`${this.api}/parking/quote`, { zoneId, durationMinutes });
  }

  listVehicles() {
    return this.http.get<Vehicle[]>(`${this.api}/vehicles`);
  }

  addVehicle(registrationNumber: string) {
    return this.http.post<Vehicle>(`${this.api}/vehicles`, { registrationNumber });
  }

  deleteVehicle(id: string) {
    return this.http.delete<void>(`${this.api}/vehicles/${id}`);
  }
}
