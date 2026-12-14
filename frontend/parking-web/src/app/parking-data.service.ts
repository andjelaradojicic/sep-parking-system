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

export type OrderStatus = 'PENDING_PAYMENT' | 'PAID' | 'PAYMENT_FAILED' | 'PAYMENT_ERROR' | 'EXPIRED';

export interface OrderResult {
  merchantOrderId: string;
  status: OrderStatus;
  pspStatus: string | null;
  paymentMethod: string | null;
  amountDecimal: string;
  currency: string;
}

export interface ActiveParkingSession {
  id: string;
  merchantOrderId: string;
  zoneName: string;
  registrationNumber: string;
  startsAt: string;
  expiresAt: string;
  remainingSeconds: number;
}

export interface ParkingHistoryItem {
  merchantOrderId: string;
  zoneName: string;
  registrationNumber: string;
  durationMinutes: number;
  amountDecimal: string;
  currency: string;
  status: OrderStatus;
  paymentStatus: string | null;
  paymentMethod: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface ParkingHistory {
  items: ParkingHistoryItem[];
  page: number;
  hasMore: boolean;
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

  getOrderResult(merchantOrderId: string) {
    return this.http.get<OrderResult>(
      `${this.api}/parking/orders/by-merchant-order/${encodeURIComponent(merchantOrderId)}`, { timeout: 12_000 }
    );
  }

  getActiveSessions() {
    return this.http.get<ActiveParkingSession[]>(`${this.api}/parking/sessions/active`);
  }

  getHistory(page: number) {
    return this.http.get<ParkingHistory>(`${this.api}/parking/history`, { params: { page } });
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
