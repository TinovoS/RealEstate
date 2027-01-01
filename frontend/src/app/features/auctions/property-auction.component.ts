import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EMPTY, Observable, Subject, catchError, filter, finalize, merge, of, switchMap, takeWhile, tap, timer } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { describeActionError } from '../properties/my-properties.page';
import { formatPrice } from '../properties/property-labels';
import { PublicProperty } from '../properties/property.models';
import { SaleProgressComponent } from '../sales/sale-progress.component';
import { AuctionOpenFormComponent } from './auction-open-form.component';
import { clock, formatTimeLeft } from './auction-time';
import { Auction } from './auction.models';
import { AuctionService } from './auction.service';

/** How often the bids of an open auction are loaded again. */
export const BIDS_REFRESH_MS = 10_000;

/** The auction on the property's page: the broker opens it, buyers bid, everyone sees the time left. */
@Component({
  selector: 'app-property-auction',
  imports: [AuctionOpenFormComponent, RouterLink, SaleProgressComponent],
  templateUrl: './property-auction.component.html',
  styleUrl: './property-auction.component.scss',
})
export class PropertyAuctionComponent {
  private readonly auctions = inject(AuctionService);
  private readonly session = inject(AuthService).session;
  private readonly bidPlaced = new Subject<void>();

  readonly property = input.required<PublicProperty>();

  protected readonly formatPrice = formatPrice;
  protected readonly formatTimeLeft = formatTimeLeft;
  protected readonly now = clock();
  protected readonly isBuyer = this.session()?.role === 'Buyer';

  /** undefined while loading, null when the property has no auction. */
  protected readonly auction = signal<Auction | null | undefined>(undefined);
  protected readonly loadError = signal('');
  protected readonly bidError = signal('');
  protected readonly sending = signal(false);

  /** What the buyer typed; null until then, so the field follows the lowest allowed bid. */
  protected readonly typed = signal<string | null>(null);

  protected readonly isOpen = computed(() => {
    const auction = this.auction();
    return !!auction && Date.parse(auction.endsAt) > this.now();
  });

  /** The representing broker can open an auction when there is none, or when the last one ended without a sale. */
  protected readonly canOpen = computed(() => this.isMyListing() && this.auction() !== undefined && !this.isOpen());

  protected readonly isRepresentedByMe = computed(() => this.property().brokerId === this.session()?.userId);

  /** The bids for a buyer: now, after each own bid, every 10 seconds, and once after the end. */
  protected readonly bids = toSignal(
    toObservable(this.auction).pipe(
      filter((auction) => !!auction && this.isBuyer),
      switchMap((auction) =>
        merge(
          timer(0, BIDS_REFRESH_MS).pipe(
            takeWhile(() => this.isOpen(), true),
            filter(() => !document.hidden),
          ),
          this.bidPlaced,
        ).pipe(
          switchMap(() =>
            this.auctions.listBids(auction!.id).pipe(
              tap(() => this.loadError.set('')),
              catchError((error: unknown) => {
                this.loadError.set(describeHttpError(error));
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
    ),
  );

  /** The lowest amount that Sales accepts now. */
  protected readonly minimum = computed(() => {
    const auction = this.auction();
    const highest = this.bids()?.[0];
    return !auction ? 0 : highest ? highest.amount + auction.minimumStep : auction.startingPrice;
  });

  protected readonly amount = computed(() => Number(this.typed() ?? this.minimum()));
  protected readonly isValid = computed(() => Number.isInteger(this.amount()) && this.amount() >= this.minimum());
  protected readonly wasOutbid = computed(() => !!this.bids()?.some((bid) => bid.isMine));

  constructor() {
    toObservable(this.property)
      .pipe(
        switchMap(() => this.load()),
        takeUntilDestroyed(),
      )
      .subscribe((auction) => this.auction.set(auction));
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit', second: '2-digit' });
  }

  protected bid(): void {
    this.sending.set(true);
    this.bidError.set('');
    this.auctions
      .placeBid(this.auction()!.id, this.amount())
      .pipe(
        finalize(() => {
          this.sending.set(false);
          this.bidPlaced.next();
        }),
      )
      .subscribe({
        next: () => this.typed.set(null),
        error: (error: unknown) => this.bidError.set(describeActionError(error)),
      });
  }

  /** Asks Sales only when the property can have an auction that this user may see. */
  private load(): Observable<Auction | null | undefined> {
    this.typed.set(null);
    if (this.property().status !== 'Listed' && !this.isMyListing()) {
      return of(null);
    }
    return this.auctions.getForProperty(this.property().id).pipe(
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 404) {
          return of(null);
        }
        this.loadError.set(describeHttpError(error));
        return of(undefined);
      }),
    );
  }

  private isMyListing(): boolean {
    return this.property().status === 'Represented' && this.isRepresentedByMe();
  }
}
