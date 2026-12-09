import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Credentials {
  email: string;
  password: string;
}

interface AuthSession {
  accessToken: string;
  expiresAt: string;
}

const sessionKey = 'parking-web.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly authUrl = `${environment.apiUrl}/api/auth`;
  private readonly currentSession = signal<AuthSession | null>(this.restoreSession());
  readonly session = this.currentSession.asReadonly();

  register(credentials: Credentials) {
    return this.http.post<void>(`${this.authUrl}/register`, credentials);
  }

  login(credentials: Credentials) {
    return this.http.post<AuthSession>(`${this.authUrl}/login`, credentials).pipe(
      tap(session => {
        sessionStorage.setItem(sessionKey, JSON.stringify(session));
        this.currentSession.set(session);
      })
    );
  }

  accessToken(): string | null {
    const session = this.currentSession();
    if (!session) return null;
    if (Date.parse(session.expiresAt) > Date.now()) return session.accessToken;

    this.clearSession();
    return null;
  }

  clearSession(): void {
    sessionStorage.removeItem(sessionKey);
    this.currentSession.set(null);
  }

  private restoreSession(): AuthSession | null {
    try {
      const session: AuthSession | null = JSON.parse(sessionStorage.getItem(sessionKey) ?? 'null');
      if (session && typeof session.accessToken === 'string' && Date.parse(session.expiresAt) > Date.now()) {
        return session;
      }
    } catch {
      // An invalid stored session is treated as signed out.
    }
    sessionStorage.removeItem(sessionKey);
    return null;
  }
}
