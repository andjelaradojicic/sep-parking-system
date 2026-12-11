import { JsonPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { environment } from '../environments/environment';

@Component({
  imports: [JsonPipe],
  template: '<pre>{{ health() | json }}</pre>'
})
export class HealthPage {
  protected readonly health = signal<unknown>(null);

  constructor() {
    inject(HttpClient).get(`${environment.apiUrl}/api/health`).subscribe({
      next: response => this.health.set(response),
      error: error => this.health.set({ error: error.message })
    });
  }
}
