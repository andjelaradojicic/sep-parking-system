import { Routes } from '@angular/router';
import { PaymentPage } from './payment/payment-page';
import { HealthPage } from './health-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', component: HealthPage },
  { path: 'pay/:paymentId', component: PaymentPage }
];
