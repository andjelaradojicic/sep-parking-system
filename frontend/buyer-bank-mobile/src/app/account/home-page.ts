import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import {
  IonButton,
  IonButtons,
  IonCard,
  IonCardContent,
  IonCardHeader,
  IonCardSubtitle,
  IonCardTitle,
  IonContent,
  IonHeader,
  IonText,
  IonTitle,
  IonToolbar,
  ViewWillEnter,
} from '@ionic/angular';

import { apiErrorMessage } from '../api-error';
import { AuthService } from '../auth/auth.service';
import { Account, BankApiService } from '../bank-api.service';

@Component({
  selector: 'app-home-page',
  imports: [
    DecimalPipe,
    RouterLink,
    IonHeader,
    IonToolbar,
    IonTitle,
    IonButtons,
    IonButton,
    IonContent,
    IonCard,
    IonCardHeader,
    IonCardTitle,
    IonCardSubtitle,
    IonCardContent,
    IonText,
  ],
  template: `
    <ion-header>
      <ion-toolbar color="primary">
        <ion-title>{{ auth.fullName() }}</ion-title>
        <ion-buttons slot="end"><ion-button (click)="logout()">Log out</ion-button></ion-buttons>
      </ion-toolbar>
    </ion-header>
    <ion-content class="ion-padding">
      @if (account(); as a) {
        <ion-card>
          <ion-card-header>
            <ion-card-subtitle>{{ a.accountNumber }}</ion-card-subtitle>
            <ion-card-title>{{ a.available | number: '1.2-2' }} {{ a.currency }}</ion-card-title>
          </ion-card-header>
          <ion-card-content>
            <p>Available to spend</p>
            <p>Account balance: {{ a.balance | number: '1.2-2' }} {{ a.currency }}</p>
            <p>Reserved by card payments: {{ a.balance - a.available | number: '1.2-2' }} {{ a.currency }}</p>
          </ion-card-content>
        </ion-card>
      } @else if (error()) {
        <ion-text color="danger"><p>{{ error() }}</p></ion-text>
      } @else {
        <p>Loading account…</p>
      }
      <ion-button expand="block" routerLink="/pay">Pay with IPS QR code</ion-button>
    </ion-content>
  `,
})
export class HomePage implements ViewWillEnter {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(BankApiService);
  private readonly router = inject(Router);

  protected readonly account = signal<Account | null>(null);
  protected readonly error = signal('');

  ionViewWillEnter(): void {
    this.error.set('');
    this.api.getAccount().subscribe({
      next: (account) => this.account.set(account),
      error: (err: unknown) => this.error.set(apiErrorMessage(err)),
    });
  }

  protected logout(): void {
    this.auth.logout();
    this.account.set(null);
    void this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
