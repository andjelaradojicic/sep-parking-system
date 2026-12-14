import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { AuthService } from './auth.service';
import { paymentReturnUrl } from './payment-return';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss'
})
export class AuthPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly register = this.route.snapshot.data['register'] === true;
  protected readonly registered = this.route.snapshot.queryParamMap.get('registered') === '1';
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.maxLength(128), Validators.minLength(this.register ? 8 : 1)]]
  });

  protected submit(): void {
    if (this.busy()) return;
    this.error.set('');
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.busy.set(true);
    const credentials = this.form.getRawValue();
    const request: Observable<unknown> = this.register
      ? this.auth.register(credentials)
      : this.auth.login(credentials);
    request.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => {
        if (this.register) {
          void this.router.navigate(['/login'], { queryParams: { registered: '1' }, replaceUrl: true });
        } else {
          const returnUrl = paymentReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
          void this.router.navigateByUrl(returnUrl ?? '/zones', { replaceUrl: true });
        }
      },
      error: (error: HttpErrorResponse) => {
        const message = error.status === 409 ? 'Nalog sa ovom imejl adresom već postoji.'
          : error.status === 401 ? 'Imejl adresa ili lozinka nije ispravna.'
          : error.status === 400 ? 'Proveri unete podatke.'
          : 'Zahtev trenutno nije uspeo. Pokušaj ponovo.';
        this.error.set(message);
      }
    });
  }
}
