import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  template: `
    <main class="page narrow">
      <section class="panel">
        <h1>Payment Service Provider</h1>
        <p>Merchants accept card and IPS QR payments through one integration; buyers are redirected here from the merchant's checkout.</p>
        @if (dashboard(); as link) {
          <a class="action primary" [routerLink]="link">Continue to dashboard</a>
        } @else {
          <a class="action primary" routerLink="/merchant/login">Merchant portal</a>
          <a class="action" routerLink="/admin/login">Administration</a>
        }
      </section>
    </main>
  `,
  styles: `
    .action {
      display: block;
      margin-top: 12px;
      padding: 10px 16px;
      border: 1px solid #1f4e79;
      border-radius: 6px;
      color: #1f4e79;
      text-align: center;
      text-decoration: none;
    }
    .action.primary {
      background: #1f4e79;
      color: #fff;
    }
  `
})
export class HomePage {
  private readonly auth = inject(AuthService);

  protected readonly dashboard = computed(() => {
    const session = this.auth.session();
    return !session ? null : session.role === 'SuperAdmin' ? '/admin/merchants' : '/merchant';
  });
}
