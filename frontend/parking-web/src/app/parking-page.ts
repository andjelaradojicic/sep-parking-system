import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

@Component({
  template: `
    <h1>{{ title }}</h1>
    <p>Ova funkcija još nije dostupna.</p>
  `
})
export class ParkingPage {
  protected readonly title = inject(ActivatedRoute).snapshot.data['title'];
}
