import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyImageComponent } from '../properties/property-image.component';
import { PropertyStagesComponent } from '../properties/property-stages.component';
import { TYPE_LABELS, describeSpace, formatPrice } from '../properties/property-labels';
import { BrokerProperty } from '../properties/property.models';
import { PropertyService } from '../properties/property.service';

/** The properties the broker represents: from here the broker changes the listing and its photos. */
@Component({
  selector: 'app-my-listings-page',
  imports: [RouterLink, PropertyImageComponent, PropertyStagesComponent],
  template: `
    <main class="page">
      <header class="heading"><h1>My listings</h1></header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (listings(); as list) {
        <ul class="rows">
          @for (property of list; track property.id) {
            <li class="row with-photo">
              @if (coverOf(property); as cover) {
                <app-property-image class="thumb" [url]="cover" [alt]="property.title" />
              } @else {
                <div class="thumb no-photo">No photos yet</div>
              }
              <div>
                <h2>{{ property.title }}</h2>
                <p class="meta">{{ property.city }}, {{ property.municipality }} · {{ typeLabels[property.type] }} · {{ describeSpace(property) }}</p>
                <p class="meta">{{ property.address }}</p>
                <p class="amount">{{ formatPrice(property.agreedPrice) }}</p>
                <app-property-stages [status]="property.status" />
              </div>
              <div class="row-actions">
                @if (property.canEdit) {
                  <a class="button" [routerLink]="['/my-listings', property.id]">Edit listing</a>
                }
                <a class="button secondary" [routerLink]="['/properties', property.id]">View</a>
              </div>
            </li>
          } @empty {
            <li class="empty-list">No listings yet. Once a seller accepts your offer and you confirm the contract, the property shows up here.</li>
          }
        </ul>
      } @else if (listings() === undefined) {
        <p class="muted">Loading…</p>
      }
    </main>
  `,
})
export class MyListingsPage {
  private readonly properties = inject(PropertyService);

  protected readonly typeLabels = TYPE_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly describeSpace = describeSpace;

  /** undefined while loading, null when it could not be loaded. */
  protected readonly listings = signal<BrokerProperty[] | null | undefined>(undefined);
  protected readonly error = signal('');

  constructor() {
    this.properties.listRepresented().subscribe({
      next: (listings) => this.listings.set(listings),
      error: (error: unknown) => {
        this.listings.set(null);
        this.error.set(describeHttpError(error));
      },
    });
  }

  protected coverOf(property: BrokerProperty): string | null {
    return property.images.find((image) => image.isCover)?.url ?? null;
  }
}
