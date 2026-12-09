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

export interface ParkingOrderRequest {
  zoneId: string;
  vehicleId: string;
  durationMinutes: number;
}

export interface ParkingOrder extends ParkingQuote {
  orderId: string;
  merchantOrderId: string;
  checkoutUrl: string;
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

  createOrder(order: ParkingOrderRequest, requestKey: string) {
    return this.http.post<ParkingOrder>(`${this.api}/parking/orders`, order, {
      headers: { 'Idempotency-Key': requestKey }
    });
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
