import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService, problemMessage } from '../auth/auth.service';
import { AdminService, CreatedMerchant, MerchantSummary, PaymentMethod } from './admin.service';

@Component({
  selector: 'app-merchants',
  imports: [DatePipe, FormsModule],
  templateUrl: './merchants.html',
  styleUrl: './merchants.scss'
})
export class MerchantsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly admin = inject(AdminService);

  protected readonly merchants = signal<MerchantSummary[]>([]);
  protected readonly methods = signal<PaymentMethod[]>([]);
  protected readonly error = signal<string | null>(null);

  protected name = '';
  protected email = '';
  protected newCodes = new Set<string>();
  protected readonly createError = signal<string | null>(null);
  protected readonly created = signal<CreatedMerchant | null>(null);
  protected readonly copied = signal<string | null>(null);

  protected readonly editing = signal<string | null>(null);
  protected editCodes = new Set<string>();
  protected readonly editError = signal<string | null>(null);

  ngOnInit() {
    this.admin.paymentMethods().subscribe(m => this.methods.set(m));
    this.load();
  }

  protected toggle(codes: Set<string>, code: string) {
    if (codes.has(code)) codes.delete(code);
    else codes.add(code);
  }

  protected create() {
    this.createError.set(null);
    this.admin.createMerchant(this.name, this.email, [...this.newCodes]).subscribe({
      next: result => {
        this.created.set(result);
        this.name = '';
        this.email = '';
        this.newCodes = new Set();
        this.load();
      },
      error: (e: HttpErrorResponse) => this.createError.set(problemMessage(e))
    });
  }

  protected copy(label: string, value: string) {
    navigator.clipboard.writeText(value).then(() => {
      this.copied.set(label);
      setTimeout(() => this.copied.update(c => (c === label ? null : c)), 1500);
    });
  }

  protected startEdit(merchant: MerchantSummary) {
    this.editError.set(null);
    this.editCodes = new Set(merchant.paymentMethods.map(m => m.code));
    this.editing.set(merchant.merchantId);
  }

  protected saveEdit(merchantId: string) {
    this.editError.set(null);
    this.admin.updateSubscription(merchantId, [...this.editCodes]).subscribe({
      next: updated => {
        this.merchants.update(list => list.map(m => (m.merchantId === merchantId ? updated : m)));
        this.editing.set(null);
      },
      error: (e: HttpErrorResponse) => this.editError.set(problemMessage(e))
    });
  }

  private load() {
    this.admin.merchants().subscribe({
      next: m => this.merchants.set(m),
      error: (e: HttpErrorResponse) => this.error.set(problemMessage(e))
    });
  }
}
