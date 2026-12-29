import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { formatPrice } from '../properties/property-labels';
import { Contract } from './brokerage.models';
import { BrokerageService, formatDate } from './brokerage.service';

/** The representation contracts of the signed-in seller or broker. */
@Component({
  selector: 'app-contracts-page',
  imports: [RouterLink],
  template: `
    <main class="page">
      <header class="heading"><h1>Contracts</h1></header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (contracts(); as list) {
        <ul class="rows">
          @for (contract of list; track contract.id) {
            <li class="row">
              <div>
                <h2><a [routerLink]="['/properties', contract.propertyId]">{{ contract.propertyTitle || 'Property' }}</a></h2>
                <p class="amount">{{ formatPrice(contract.agreedPrice) }}</p>
                <p>
                  @if (isBroker) {
                    Seller: <a [href]="'mailto:' + contract.sellerEmail">{{ contract.sellerEmail }}</a>
                  } @else {
                    Broker: <a [href]="'mailto:' + contract.brokerEmail">{{ contract.brokerEmail }}</a>
                  }
                </p>
                <p class="meta">Signed {{ formatDate(contract.signedAt) }}</p>
                @if (contract.soldAt) {
                  <span class="status sold">Sold {{ formatDate(contract.soldAt) }}</span>
                } @else if (contract.saleFailedAt) {
                  <span class="status">A sale failed {{ formatDate(contract.saleFailedAt) }}; the broker can try again</span>
                } @else {
                  <span class="status">Not sold yet</span>
                }
              </div>
            </li>
          } @empty {
            <li class="empty-list">No contracts yet.</li>
          }
        </ul>
      } @else if (contracts() === undefined) {
        <p>Loading…</p>
      }
    </main>
  `,
  styleUrl: './brokerage-list.scss',
})
export class ContractsPage {
  private readonly brokerage = inject(BrokerageService);

  protected readonly formatPrice = formatPrice;
  protected readonly formatDate = formatDate;
  protected readonly isBroker = inject(AuthService).session()?.role === 'Broker';

  /** undefined while loading, null when it could not be loaded. */
  protected readonly contracts = signal<Contract[] | null | undefined>(undefined);
  protected readonly error = signal('');

  constructor() {
    this.brokerage.listContracts().subscribe({
      next: (contracts) => this.contracts.set(contracts),
      error: (error: unknown) => {
        this.contracts.set(null);
        this.error.set(describeHttpError(error));
      },
    });
  }
}
