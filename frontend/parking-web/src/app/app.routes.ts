import { Routes } from '@angular/router';
import { requireAuth } from './auth/auth.guard';
import { AuthPage } from './auth/auth-page';
import { PurchasePage } from './purchase/purchase-page';
import { ActiveSessionsPage } from './parking-read/active-sessions-page';
import { HistoryPage } from './parking-read/history-page';
import { PaymentResultPage } from './parking-read/payment-result-page';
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
      { path: 'sessions', component: ActiveSessionsPage },
      { path: 'history', component: HistoryPage },
      { path: 'payment/result', component: PaymentResultPage },
      { path: 'payment/success', component: PaymentResultPage },
      { path: 'payment/failed', component: PaymentResultPage },
      { path: 'payment/error', component: PaymentResultPage }
    ]
  },
  { path: '**', redirectTo: 'zones' }
];
