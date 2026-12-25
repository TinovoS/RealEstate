import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyImageComponent } from '../properties/property-image.component';
import { STATUS_LABELS, TYPE_LABELS, describeSpace, formatPrice } from '../properties/property-labels';
import { BrokerProperty } from '../properties/property.models';
import { PropertyService } from '../properties/property.service';

/** The properties the broker represents (PR-6, FE-B1): from here the broker changes the listing and its photos. */
@Component({
  selector: 'app-my-listings-page',
  imports: [RouterLink, PropertyImageComponent],
  template: `
    <main class="page">
      <header class="heading"><h1>My listings</h1></header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (listings(); as list) {
        <ul class="rows">
          @for (property of list; track property.id) {
            <li class="row listing">
              @if (coverOf(property); as cover) {
                <app-property-image class="thumb" [url]="cover" [alt]="property.title" />
              } @else {
                <div class="thumb cover empty">No photos</div>
              }
              <div>
                <h2>{{ property.title }}</h2>
                <p class="meta">{{ property.city }}, {{ property.municipality }} · {{ typeLabels[property.type] }} · {{ describeSpace(property) }}</p>
                <p class="meta">{{ property.address }}</p>
                <p class="amount">{{ formatPrice(property.agreedPrice) }}</p>
                <span class="status">{{ statusLabels[property.status] }}</span>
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
        <p>Loading…</p>
      }
    </main>
  `,
  styleUrl: './brokerage-list.scss',
  styles: `
    .listing { grid-template-columns: 140px 1fr auto; }
    .thumb { height: 100px; border-radius: 8px; }
    @media (max-width: 700px) { .listing { grid-template-columns: 1fr; } }
  `,
})
export class MyListingsPage {
  private readonly properties = inject(PropertyService);

  protected readonly statusLabels = STATUS_LABELS;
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
