import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, map, of, switchMap, tap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyAuctionComponent } from '../auctions/property-auction.component';
import { OfferFormComponent } from '../brokerage/offer-form.component';
import { PropertyImageComponent } from './property-image.component';
import { CONDITION_LABELS, HEATING_LABELS, STATUS_LABELS, TYPE_LABELS, describeSpace, formatPrice, formatPricePerM2 } from './property-labels';
import { PropertyService } from './property.service';

/** One property with its gallery, as everyone sees it (no seller, address or expected price). */
@Component({
  selector: 'app-property-detail-page',
  imports: [RouterLink, PropertyImageComponent, OfferFormComponent, PropertyAuctionComponent],
  templateUrl: './property-detail.page.html',
  styleUrl: './property-detail.page.scss',
})
export class PropertyDetailPage {
  private readonly properties = inject(PropertyService);

  protected readonly typeLabels = TYPE_LABELS;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly heatingLabels = HEATING_LABELS;
  protected readonly conditionLabels = CONDITION_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly formatPricePerM2 = formatPricePerM2;
  protected readonly describeSpace = describeSpace;

  private readonly auth = inject(AuthService);

  protected readonly error = signal('');
  protected readonly selected = signal(0);

  /** undefined while loading, null when it could not be loaded. */
  protected readonly property = toSignal(
    inject(ActivatedRoute).paramMap.pipe(
      map((params) => params.get('id') ?? ''),
      tap(() => this.selected.set(0)),
      switchMap((id) =>
        this.properties.get(id).pipe(
          catchError((error: unknown) => {
            this.error.set(describeHttpError(error));
            return of(null);
          }),
        ),
      ),
    ),
    { initialValue: undefined },
  );

  /** A broker looking at a property open for brokers can send an offer. */
  protected readonly canOffer = computed(
    () => this.auth.session()?.role === 'Broker' && this.property()?.status === 'OpenForBrokers',
  );

  /** The image shown large. */
  protected readonly current = computed(() => this.property()?.images[this.selected()] ?? null);

  /** The equipment that is there, as short labels. */
  protected readonly features = computed(() => {
    const property = this.property();
    if (!property) {
      return [];
    }
    return [
      property.isFurnished && 'Furnished',
      property.hasElevator && 'Elevator',
      property.hasTerrace && 'Terrace',
      property.hasParking && 'Parking',
    ].filter((feature): feature is string => !!feature);
  });
}
