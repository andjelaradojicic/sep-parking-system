import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  IonButton,
  IonContent,
  IonHeader,
  IonInput,
  IonItem,
  IonList,
  IonText,
  IonTitle,
  IonToolbar,
} from '@ionic/angular';

import { apiErrorMessage } from '../api-error';
import { AuthService } from './auth.service';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, IonHeader, IonToolbar, IonTitle, IonContent, IonList, IonItem, IonInput, IonButton, IonText],
  template: `
    <ion-header>
      <ion-toolbar color="primary"><ion-title>Buyer Bank</ion-title></ion-toolbar>
    </ion-header>
    <ion-content class="ion-padding">
      <form [formGroup]="form" (ngSubmit)="submit()">
        <ion-list>
          <ion-item>
            <ion-input label="Username" labelPlacement="stacked" formControlName="username" autocomplete="username" />
          </ion-item>
          <ion-item>
            <ion-input label="Password" labelPlacement="stacked" type="password" formControlName="password" autocomplete="current-password" />
          </ion-item>
        </ion-list>
        @if (error()) {
          <ion-text color="danger"><p>{{ error() }}</p></ion-text>
        }
        <ion-button expand="block" type="submit" [disabled]="form.invalid || busy()">Log in</ion-button>
      </form>
    </ion-content>
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected submit(): void {
    const { username, password } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set('');
    this.auth.login(username.trim(), password).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset();
        void this.router.navigateByUrl('/home', { replaceUrl: true });
      },
      error: (err: unknown) => {
        this.busy.set(false);
        this.error.set(apiErrorMessage(err));
      },
    });
  }
}
