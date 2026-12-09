import { Routes } from '@angular/router';
import { requireAuth } from './auth/auth.guard';
import { AuthPage } from './auth/auth-page';
import { ParkingPage } from './parking-page';
import { PurchasePage } from './purchase/purchase-page';
import { VehiclesPage } from './vehicles/vehicles-page';
import { ZonesPage } from './zones/zones-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'zones' },
  { path: 'login', component: AuthPage },
  { path: 'register', component: AuthPage, data: { register: true } },
  { path: 'zones', component: ZonesPage },
  {
    path: '',
    canActivateChild: [requireAuth],
    children: [
      { path: 'vehicles', component: VehiclesPage },
      { path: 'purchase', component: PurchasePage },
      { path: 'sessions', component: ParkingPage, data: { title: 'Aktivne sesije' } },
      { path: 'history', component: ParkingPage, data: { title: 'Istorija parkiranja' } },
      { path: 'payment/success', component: ParkingPage, data: { title: 'Rezultat plaćanja' } },
      { path: 'payment/failed', component: ParkingPage, data: { title: 'Rezultat plaćanja' } },
      { path: 'payment/error', component: ParkingPage, data: { title: 'Rezultat plaćanja' } }
    ]
  },
  { path: '**', redirectTo: 'zones' }
];
