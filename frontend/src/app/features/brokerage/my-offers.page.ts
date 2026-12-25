import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable, forkJoin } from 'rxjs';
import { describeHttpError } from '../../core/http/http-errors';
import { describeActionError } from '../properties/my-properties.page';
import { formatPrice } from '../properties/property-labels';
import { BrokerOffer, Contract, OFFER_STATUS_LABELS } from './brokerage.models';
import { BrokerageService, formatDate } from './brokerage.service';

/** The broker's offers (FE-B1): withdraw a waiting one, confirm the contract once the seller accepted. */
@Component({
  selector: 'app-my-offers-page',
  imports: [RouterLink],
  templateUrl: './my-offers.page.html',
  styleUrl: './brokerage-list.scss',
})
export class MyOffersPage {
  private readonly brokerage = inject(BrokerageService);

  protected readonly statusLabels = OFFER_STATUS_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly formatDate = formatDate;

  /** undefined while loading, null when it could not be loaded. */
  protected readonly offers = signal<BrokerOffer[] | null | undefined>(undefined);
  protected readonly contracts = signal<Contract[]>([]);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busyId = signal<string | null>(null);

  /** The offers that already have a signed contract. */
  protected readonly signedOfferIds = computed(() => new Set(this.contracts().map((contract) => contract.offerId)));

  constructor() {
    this.load();
  }

  protected withdraw(offer: BrokerOffer): void {
    if (!confirm(`Withdraw your offer for "${offer.propertyTitle}"? You can send a new one afterwards.`)) {
      return;
    }
    this.run(offer, this.brokerage.withdraw(offer.id), 'Offer withdrawn.');
  }

  protected confirmContract(offer: BrokerOffer): void {
    const question =
      `Confirm the representation contract for "${offer.propertyTitle}" at ${formatPrice(offer.amount)}?\n\n` +
      'You and the seller get each other\'s email, and you take over the listing.';
    if (!confirm(question)) {
      return;
    }
    this.run(offer, this.brokerage.signContract(offer.id), 'Contract signed. The property is now yours to run in My listings.');
  }

  private run(offer: BrokerOffer, action: Observable<unknown>, done: string): void {
    this.busyId.set(offer.id);
    this.error.set('');
    this.message.set('');
    action.subscribe({
      next: () => {
        this.busyId.set(null);
        this.message.set(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busyId.set(null);
        this.error.set(describeActionError(error));
      },
    });
  }

  private load(): void {
    forkJoin({ offers: this.brokerage.listMyOffers(), contracts: this.brokerage.listContracts() }).subscribe({
      next: ({ offers, contracts }) => {
        this.contracts.set(contracts);
        this.offers.set(offers);
      },
      error: (error: unknown) => {
        this.offers.set(null);
        this.error.set(describeHttpError(error));
      },
    });
  }
}
