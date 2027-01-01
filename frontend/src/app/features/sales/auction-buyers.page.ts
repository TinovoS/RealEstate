import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, finalize, forkJoin, map, of, switchMap } from 'rxjs';
import { describeHttpError } from '../../core/http/http-errors';
import { UserService } from '../../core/users/user.service';
import { clock, formatTimeLeft } from '../auctions/auction-time';
import { Auction } from '../auctions/auction.models';
import { AuctionService } from '../auctions/auction.service';
import { formatDate } from '../brokerage/brokerage.service';
import { describeActionError } from '../properties/my-properties.page';
import { formatPrice } from '../properties/property-labels';
import { AuctionBuyer, Sale } from './sale.models';
import { SaleService } from './sale.service';

/** What the page needs about one auction. */
interface AuctionResult {
  auction: Auction;
  buyers: AuctionBuyer[];

  /** My sales in this auction, the newest first. */
  sales: Sale[];

  /** Names of the buyers by id; a name that did not load is missing. */
  names: Record<string, string>;
}

/** The broker sees the buyers of an auction and chooses one of them. */
@Component({
  selector: 'app-auction-buyers-page',
  imports: [RouterLink],
  templateUrl: './auction-buyers.page.html',
})
export class AuctionBuyersPage {
  private readonly auctions = inject(AuctionService);
  private readonly sales = inject(SaleService);
  private readonly users = inject(UserService);
  private readonly router = inject(Router);

  protected readonly propertyId = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  protected readonly formatDate = formatDate;
  protected readonly formatPrice = formatPrice;
  protected readonly formatTimeLeft = formatTimeLeft;
  protected readonly now = clock();

  /** undefined while loading, null when it could not be loaded. */
  protected readonly result = signal<AuctionResult | null | undefined>(undefined);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly ended = signal(false);

  protected readonly isOpen = computed(() => {
    const result = this.result();
    return !!result && Date.parse(result.auction.endsAt) > this.now();
  });

  /** The sale with the chosen buyer. After a "No" there is none, and the broker chooses again. */
  protected readonly current = computed(() => this.result()?.sales.find((sale) => sale.status !== 'Declined'));
  protected readonly canChoose = computed(() => !this.isOpen() && !this.current() && !this.ended());

  constructor() {
    this.auctions
      .getForProperty(this.propertyId)
      .pipe(
        switchMap((auction) => forkJoin({ auction: of(auction), buyers: this.sales.listBuyers(auction.id), sales: this.sales.listMine() })),
        switchMap(({ auction, buyers, sales }) =>
          this.loadNames(buyers).pipe(
            map((names) => ({ auction, buyers, names, sales: sales.filter((sale) => sale.auctionId === auction.id) })),
          ),
        ),
      )
      .subscribe({
        next: (result) => this.result.set(result),
        error: (error: unknown) => {
          this.result.set(null);
          this.error.set(describeHttpError(error));
        },
      });
  }

  protected nameOf(result: AuctionResult, buyerId: string): string {
    return result.names[buyerId] ?? 'Buyer';
  }

  protected saidNo(result: AuctionResult, buyerId: string): boolean {
    return result.sales.some((sale) => sale.buyerId === buyerId && sale.status === 'Declined');
  }

  protected choose(buyer: AuctionBuyer): void {
    this.busy.set(true);
    this.error.set('');
    this.sales
      .choose(buyer.bidId)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (sale) => void this.router.navigate(['/sales', sale.id]),
        error: (error: unknown) => this.error.set(describeActionError(error)),
      });
  }

  protected endWithoutSale(auction: Auction): void {
    if (!confirm('End this auction without a sale? You cannot choose any of these buyers afterwards.')) {
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.sales
      .endWithoutSale(auction.id)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => this.ended.set(true),
        error: (error: unknown) => this.error.set(describeActionError(error)),
      });
  }

  /** One call per buyer. A failed call only leaves that buyer without a name. */
  private loadNames(buyers: AuctionBuyer[]) {
    if (buyers.length === 0) {
      return of({});
    }
    return forkJoin(
      buyers.map(({ buyerId }) =>
        this.users.getProfile(buyerId).pipe(
          map((user) => [[buyerId, `${user.firstName} ${user.lastName}`]]),
          catchError(() => of([])),
        ),
      ),
    ).pipe(map((names) => Object.fromEntries(names.flat()) as Record<string, string>));
  }
}
