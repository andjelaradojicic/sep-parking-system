import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { environment } from '../../environments/environment';

export type Role = 'SuperAdmin' | 'Merchant';

export interface Session {
  token: string;
  role: Role;
  name: string;
  expiresAt: string;
  mustChangePassword: boolean;
}

interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  mustChangePassword?: boolean;
}

const STORAGE_KEY = 'psp-session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiUrl}/api/auth`;

  readonly session = signal<Session | null>(this.restore());

  loginAdmin(username: string, password: string) {
    return this.http
      .post<LoginResponse>(`${this.baseUrl}/admin/login`, { username, password })
      .pipe(tap(r => this.start(r, 'SuperAdmin')));
  }

  loginMerchant(merchantId: string, password: string) {
    return this.http
      .post<LoginResponse>(`${this.baseUrl}/merchant/login`, { merchantId, password })
      .pipe(tap(r => this.start(r, 'Merchant')));
  }

  changePassword(currentPassword: string, newPassword: string) {
    return this.http
      .post<void>(`${this.baseUrl}/merchant/change-password`, { currentPassword, newPassword })
      .pipe(tap(() => this.save({ ...this.session()!, mustChangePassword: false })));
  }

  logout() {
    const role = this.session()?.role;
    this.save(null);
    this.router.navigate([role === 'Merchant' ? '/merchant/login' : '/admin/login']);
  }

  private start(response: LoginResponse, role: Role) {
    const payload = JSON.parse(atob(response.accessToken.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    this.save({
      token: response.accessToken,
      role,
      name: payload.name,
      expiresAt: response.expiresAt,
      mustChangePassword: response.mustChangePassword ?? false
    });
  }

  private save(session: Session | null) {
    if (session) sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    else sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(session);
  }

  private restore(): Session | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as Session;
    return Date.parse(session.expiresAt) > Date.now() ? session : null;
  }
}

export function problemMessage(e: HttpErrorResponse): string {
  const errors = e.error?.errors as Record<string, string[]> | undefined;
  if (errors) return Object.values(errors).flat().join(' ');
  return e.error?.title ?? 'Something went wrong. Please try again.';
}
