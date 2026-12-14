import { Routes } from '@angular/router';
import { CheckoutPage } from './checkout/checkout';
import { LoginPage } from './login/login';
import { MerchantsPage } from './admin/merchants';
import { ChangePasswordPage } from './merchant/change-password';
import { MerchantHomePage } from './merchant/merchant-home';
import { adminGuard, merchantGuard } from './auth/auth.guards';
import { HomePage } from './home/home';

export const routes: Routes = [
  { path: '', component: HomePage, pathMatch: 'full' },
  { path: 'checkout/:id', component: CheckoutPage },
  { path: 'checkout/:id/result', component: CheckoutPage },
  { path: 'admin/login', component: LoginPage, data: { role: 'SuperAdmin' } },
  { path: 'admin/merchants', component: MerchantsPage, canActivate: [adminGuard] },
  { path: 'admin', redirectTo: 'admin/merchants', pathMatch: 'full' },
  { path: 'merchant/login', component: LoginPage, data: { role: 'Merchant' } },
  { path: 'merchant/change-password', component: ChangePasswordPage, canActivate: [merchantGuard] },
  { path: 'merchant', component: MerchantHomePage, canActivate: [merchantGuard] },
  { path: '**', redirectTo: '' }
];
