import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyImageComponent } from '../properties/property-image.component';
import { TYPE_LABELS, describeSpace, formatPrice } from '../properties/property-labels';
import { PublicProperty } from '../properties/property.models';
import { PropertyService } from '../properties/property.service';
import { clock, formatTimeLeft } from './auction-time';
import { Auction } from './auction.models';
import { AuctionService } from './auction.service';

/** An open auction with its property, which comes from another service. */
interface AuctionRow {
  auction: Auction;
  property: PublicProperty;
}

/** The open auctions, the first to end first. Each row leads to the property, where buyers bid. */
@Component({
  selector: 'app-auctions-page',
  imports: [RouterLink, PropertyImageComponent],
  template: `
    <main class="page">
      <header class="heading"><h1>Open auctions</h1></header>
      @if (rows(); as list) {
        <ul class="rows">
          @for (row of list; track row.auction.id) {
            <li class="row with-photo">
              @if (coverOf(row.property); as cover) {
                <app-property-image class="thumb" [url]="cover" [alt]="row.property.title" />
              } @else {
                <div class="thumb no-photo">No photos yet</div>
              }
              <div>
                <h2>{{ row.property.title }}</h2>
                <p class="meta">{{ row.property.city }}, {{ row.property.municipality }} · {{ typeLabels[row.property.type] }} · {{ describeSpace(row.property) }}</p>
                <p class="amount">{{ formatPrice(row.auction.startingPrice) }}</p>
                <p class="meta">Starting price</p>
              </div>
              <div class="row-actions">
                <p class="time" role="timer">Ends in <strong>{{ formatTimeLeft(row.auction.endsAt, now()) }}</strong></p>
                <a class="button" [routerLink]="['/properties', row.property.id]">See the auction</a>
              </div>
            </li>
          } @empty {
            <li class="empty-list">No auctions are open right now. A property shows up here once its broker opens an auction.</li>
          }
        </ul>
      } @else if (rows() === null) {
        <p class="error" role="alert">Could not load the auctions. {{ error() }}</p>
      } @else {
        <p class="muted">Loading…</p>
      }
    </main>
  `,
  styles: `
    .time { margin: 0; color: var(--muted); font-variant-numeric: tabular-nums; }
    .time strong { display: block; color: var(--text); font-size: 1.15rem; }
  `,
})
export class AuctionsPage {
  private readonly properties = inject(PropertyService);

  protected readonly typeLabels = TYPE_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly describeSpace = describeSpace;
  protected readonly formatTimeLeft = formatTimeLeft;
  protected readonly now = clock();

  protected readonly error = signal('');

  private readonly loaded = toSignal(
    inject(AuctionService)
      .listOpen()
      .pipe(
        switchMap((auctions) => (auctions.length ? forkJoin(auctions.map((auction) => this.withProperty(auction))) : of([]))),
        map((rows) => rows.filter((row) => row !== null)),
        catchError((error: unknown) => {
          this.error.set(describeHttpError(error));
          return of(null);
        }),
      ),
    { initialValue: undefined },
  );

  /** The auctions that are still open now; undefined while loading, null when they could not be loaded. */
  protected readonly rows = computed(() => this.loaded()?.filter((row) => Date.parse(row.auction.endsAt) > this.now()) ?? this.loaded());

  protected coverOf(property: PublicProperty): string | null {
    return property.images.find((image) => image.isCover)?.url ?? null;
  }

  /** The auction with its property, or null when this user may not see the property. */
  private withProperty(auction: Auction): Observable<AuctionRow | null> {
    return this.properties.get(auction.propertyId).pipe(
      map((property) => ({ auction, property })),
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 404) {
          return of(null);
        }
        throw error;
      }),
    );
  }
}
