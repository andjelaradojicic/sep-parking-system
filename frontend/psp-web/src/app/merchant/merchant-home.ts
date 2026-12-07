import { Component, inject } from '@angular/core';
import { AuthService } from '../auth/auth.service';

/** Placeholder until the merchant portal (profile, URLs, payment methods) is built in Celina 5. */
@Component({
  selector: 'app-merchant-home',
  template: `
    <main class="page narrow">
      <section class="panel">
        <h1>Merchant portal</h1>
        <p>Signed in as <code>{{ auth.session()?.name }}</code>.</p>
        <button type="button" class="link" (click)="auth.logout()">Sign out</button>
      </section>
    </main>
  `
})
export class MerchantHomePage {
  protected readonly auth = inject(AuthService);
}
