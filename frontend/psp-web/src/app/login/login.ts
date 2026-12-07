import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { AuthService, Role, problemMessage } from '../auth/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  templateUrl: './login.html'
})
export class LoginPage {
  /** Set from the route data. */
  readonly role = input.required<Role>();

  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected username = '';
  protected password = '';
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected submit() {
    this.busy.set(true);
    this.error.set(null);

    const login = this.role() === 'SuperAdmin'
      ? this.auth.loginAdmin(this.username, this.password)
      : this.auth.loginMerchant(this.username, this.password);

    login.subscribe({
      next: () => {
        const session = this.auth.session()!;
        this.router.navigate([
          session.role === 'SuperAdmin' ? '/admin/merchants'
            : session.mustChangePassword ? '/merchant/change-password' : '/merchant'
        ]);
      },
      error: (e: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(e.status === 401 ? 'Invalid credentials.' : problemMessage(e));
      }
    });
  }
}
