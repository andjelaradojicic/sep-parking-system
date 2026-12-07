import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService, problemMessage } from '../auth/auth.service';
import { MerchantPaymentMethod } from '../admin/admin.service';
import { MerchantProfile, MerchantService, MerchantUrls } from './merchant.service';

@Component({
  selector: 'app-merchant-home',
  imports: [FormsModule],
  templateUrl: './merchant-home.html',
  styleUrl: './merchant-home.scss'
})
export class MerchantHomePage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly merchantService = inject(MerchantService);

  protected readonly profile = signal<MerchantProfile | null>(null);
  protected readonly methods = signal<MerchantPaymentMethod[]>([]);
  protected urls: MerchantUrls = { successUrl: '', failedUrl: '', errorUrl: '', notificationUrl: '' };
  protected readonly urlsError = signal<string | null>(null);
  protected readonly urlsSaved = signal(false);
  protected readonly methodsError = signal<string | null>(null);
  protected readonly busyCode = signal<string | null>(null);

  ngOnInit() {
    this.merchantService.profile().subscribe({
      next: p => {
        this.profile.set(p);
        this.urls = { successUrl: p.successUrl, failedUrl: p.failedUrl, errorUrl: p.errorUrl, notificationUrl: p.notificationUrl ?? '' };
      },
      error: (e: HttpErrorResponse) => this.urlsError.set(problemMessage(e))
    });
    this.loadMethods();
  }

  protected saveUrls() {
    this.urlsError.set(null);
    this.urlsSaved.set(false);
    this.merchantService.updateUrls(this.urls).subscribe({
      next: p => {
        this.profile.set(p);
        this.urlsSaved.set(true);
      },
      error: (e: HttpErrorResponse) => this.urlsError.set(problemMessage(e))
    });
  }

  protected toggle(method: MerchantPaymentMethod, checkbox: HTMLInputElement) {
    const isActive = checkbox.checked;
    this.methodsError.set(null);
    this.busyCode.set(method.code);
    this.merchantService.setPaymentMethodActive(method.code, isActive).subscribe({
      next: updated => {
        this.methods.update(list => list.map(m => (m.code === updated.code ? updated : m)));
        this.busyCode.set(null);
      },
      error: (e: HttpErrorResponse) => {
        this.methodsError.set(problemMessage(e));
        this.busyCode.set(null);
        checkbox.checked = method.isActive;
      }
    });
  }

  private loadMethods() {
    this.merchantService.paymentMethods().subscribe({
      next: m => this.methods.set(m),
      error: (e: HttpErrorResponse) => this.methodsError.set(problemMessage(e))
    });
  }
}
