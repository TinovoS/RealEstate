import { Component, inject, signal } from '@angular/core';
import { catchError, forkJoin, map, of } from 'rxjs';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { describeHttpError } from '../../core/http/http-errors';
import { describeActionError } from '../properties/my-properties.page';
import { formatPrice } from '../properties/property-labels';
import { BrokerStats, OFFER_STATUS_LABELS, PropertyOffers, SellerOffer, describeStats } from './brokerage.models';
import { BrokerageService, formatDate } from './brokerage.service';

/** The seller's view of the broker offers for one property, and choosing a broker. */
@Component({
  selector: 'app-property-offers-page',
  imports: [RouterLink],
  templateUrl: './property-offers.page.html',
  styleUrl: './brokerage-list.scss',
})
export class PropertyOffersPage {
  private readonly brokerage = inject(BrokerageService);
  private readonly propertyId = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  protected readonly statusLabels = OFFER_STATUS_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly formatDate = formatDate;
  protected readonly describeStats = describeStats;

  /** The results of each broker who sent an offer, by broker id; a broker whose stats did not load is missing. */
  protected readonly stats = signal<Record<string, BrokerStats>>({});

  /** undefined while loading, null when it could not be loaded. */
  protected readonly offers = signal<PropertyOffers | null | undefined>(undefined);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);

  constructor() {
    this.brokerage.offersForProperty(this.propertyId).subscribe({
      next: (offers) => {
        this.offers.set(offers);
        this.loadStats(offers);
      },
      error: (error: unknown) => {
        this.offers.set(null);
        this.error.set(describeHttpError(error));
      },
    });
  }

  protected choose(offer: SellerOffer): void {
    const question =
      `Choose ${offer.brokerName || 'this broker'} for ${formatPrice(offer.amount)}?\n\n` +
      'The other offers will be declined and the broker will confirm the contract. This cannot be undone.';
    if (!confirm(question)) {
      return;
    }

    this.busy.set(true);
    this.error.set('');
    this.brokerage.accept(offer.id).subscribe({
      next: (offers) => {
        this.busy.set(false);
        this.offers.set(offers);
        this.message.set('Broker chosen. They will now confirm the representation contract, and you will get an email.');
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(describeActionError(error));
      },
    });
  }

  /** One call per broker. The stats only help the choice, so a failed call just leaves that broker without them. */
  private loadStats(offers: PropertyOffers): void {
    const brokerIds = [...new Set(offers.offers.map((offer) => offer.brokerId))];
    if (brokerIds.length === 0) {
      return;
    }

    forkJoin(brokerIds.map((id) => this.brokerage.brokerStats(id).pipe(catchError(() => of(null)))))
      .pipe(map((results) => results.filter((stats): stats is BrokerStats => stats !== null)))
      .subscribe((results) => this.stats.set(Object.fromEntries(results.map((stats) => [stats.brokerId, stats]))));
  }
}
