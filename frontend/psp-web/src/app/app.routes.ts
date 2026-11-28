import { Routes } from '@angular/router';
import { CheckoutPage } from './checkout/checkout';

export const routes: Routes = [
  { path: 'checkout/:id', component: CheckoutPage }
];
