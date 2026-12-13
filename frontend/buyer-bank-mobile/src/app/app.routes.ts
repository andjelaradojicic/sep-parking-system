import { Routes } from '@angular/router';

import { authGuard } from './auth/auth.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./auth/login-page').then((m) => m.LoginPage) },
  {
    path: 'home',
    canActivate: [authGuard],
    loadComponent: () => import('./account/home-page').then((m) => m.HomePage),
  },
  {
    path: 'pay',
    canActivate: [authGuard],
    loadComponent: () => import('./qr/pay-page').then((m) => m.PayPage),
  },
  { path: '', pathMatch: 'full', redirectTo: 'home' },
  { path: '**', redirectTo: 'home' },
];
