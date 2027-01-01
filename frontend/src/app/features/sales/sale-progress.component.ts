import { Component, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { Auction } from '../auctions/auction.models';
import { Sale, SaleStatus } from './sale.models';
import { SaleService } from './sale.service';

const CHOOSING = 'The auction has ended. The broker is choosing a buyer.';

/** What a seller sees: how far the sale is, never the price. */
const SELLER_TEXTS: Record<SaleStatus, string> = {
  WaitingForAnswers: 'The auction has ended. The broker chose a buyer, and both must still confirm.',
  Agreed: 'The auction has ended. The broker and the buyer agreed and exchanged contacts.',
  Declined: CHOOSING,
  Sold: 'The broker and the buyer confirmed the sale.',
  Failed: 'The sale did not go through. The broker can open a new auction.',
};

/** What happens after an auction, on the property's page: the next step for the broker and the chosen buyer, a status for the seller. */
@Component({
  selector: 'app-sale-progress',
  imports: [RouterLink],
  template: `
    @if (sale(); as sale) {
      <p>The auction has ended, and the broker chose you.</p>
      <p><a class="button" [routerLink]="['/sales', sale.id]">See the sale</a></p>
    } @else if (isMine()) {
      <p>The auction has ended.</p>
      <p><a class="button" [routerLink]="['/my-listings', auction().propertyId, 'buyers']">Choose a buyer</a></p>
    } @else {
      <p>{{ text() }}</p>
    }
  `,
})
export class SaleProgressComponent {
  private readonly sales = inject(SaleService);
  private readonly role = inject(AuthService).session()?.role;

  /** The auction that has ended. */
  readonly auction = input.required<Auction>();

  /** True for the broker who represents the property. */
  readonly isMine = input(false);

  /** The sale of the chosen buyer; other users have none. */
  protected readonly sale = toSignal(toObservable(this.auction).pipe(switchMap((auction) => this.saleOfBuyer(auction))));
  protected readonly text = toSignal(toObservable(this.auction).pipe(switchMap((auction) => this.textFor(auction))), {
    initialValue: CHOOSING,
  });

  private saleOfBuyer(auction: Auction): Observable<Sale | undefined> {
    if (this.role !== 'Buyer') {
      return of(undefined);
    }
    return this.sales.listMine().pipe(
      map((sales) => sales.find((sale) => sale.auctionId === auction.id && sale.status !== 'Declined')),
      catchError(() => of(undefined)),
    );
  }

  /** A 404 means that no buyer is chosen, or that another seller owns the property. */
  private textFor(auction: Auction): Observable<string> {
    if (this.role !== 'Seller') {
      return of(CHOOSING);
    }
    return this.sales.statusForSeller(auction.propertyId).pipe(
      map((status) => SELLER_TEXTS[status]),
      catchError(() => of(CHOOSING)),
    );
  }
}
