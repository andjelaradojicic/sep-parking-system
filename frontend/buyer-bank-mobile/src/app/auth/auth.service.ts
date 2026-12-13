import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { environment } from '../../environments/environment';

interface Session {
  accessToken: string;
  expiresAt: string;
  fullName: string;
}

const StorageKey = 'buyer-bank-session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(this.restore());

  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly fullName = computed(() => this.session()?.fullName ?? '');

  isLoggedIn(): boolean {
    const session = this.session();
    return session !== null && new Date(session.expiresAt) > new Date();
  }

  login(username: string, password: string): Observable<Session> {
    return this.http
      .post<Session>(`${environment.apiUrl}/api/mobile/auth/login`, { username, password })
      .pipe(
        tap((session) => {
          localStorage.setItem(StorageKey, JSON.stringify(session));
          this.session.set(session);
        }),
      );
  }

  logout(): void {
    localStorage.removeItem(StorageKey);
    this.session.set(null);
  }

  private restore(): Session | null {
    const raw = localStorage.getItem(StorageKey);
    return raw ? (JSON.parse(raw) as Session) : null;
  }
}
