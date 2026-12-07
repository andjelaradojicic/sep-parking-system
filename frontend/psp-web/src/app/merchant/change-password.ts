import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { AuthService, problemMessage } from '../auth/auth.service';

@Component({
  selector: 'app-change-password',
  imports: [FormsModule],
  templateUrl: './change-password.html'
})
export class ChangePasswordPage {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected currentPassword = '';
  protected newPassword = '';
  protected confirmPassword = '';
  protected readonly error = signal<string | null>(null);

  protected submit() {
    this.error.set(null);
    this.auth.changePassword(this.currentPassword, this.newPassword).subscribe({
      next: () => this.router.navigate(['/merchant']),
      error: (e: HttpErrorResponse) => this.error.set(problemMessage(e))
    });
  }
}
