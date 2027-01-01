import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyImageComponent } from '../properties/property-image.component';
import { TYPE_LABELS, describeSpace, formatPrice } from '../properties/property-labels';
import { PROPERTY_TYPES, PropertyType } from '../properties/property.models';
import { PropertyService } from '../properties/property.service';

/** The first thing a seller or a broker does. Buyers start with the search. */
const START: Record<string, { text: string; label: string; path: string; query?: Record<string, string> }> = {
  Seller: {
    text: 'Selling something? Describe the property, add photos and let brokers send you their offers.',
    label: 'New property',
    path: '/my-properties/new',
  },
  Broker: {
    text: 'Looking for a new listing? Pick a property that is open for offers and tell its seller what you would get for it.',
    label: 'Open for offers',
    path: '/properties',
    query: { tab: 'open' },
  },
};

/** Start page: a quick search, the first step for the role and the newest properties. */
@Component({
  selector: 'app-home-page',
  imports: [ReactiveFormsModule, RouterLink, PropertyImageComponent],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly router = inject(Router);
  private readonly session = inject(AuthService).session;

  protected readonly types = PROPERTY_TYPES;
  protected readonly typeLabels = TYPE_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly describeSpace = describeSpace;

  protected readonly start = computed(() => START[this.session()?.role ?? '']);

  protected readonly form = inject(FormBuilder).group({
    city: [''],
    type: ['' as PropertyType | ''],
    maxPrice: [null as number | null],
  });

  /** Why the properties could not be loaded, e.g. the gateway is not running. */
  protected readonly error = signal('');

  /** undefined while loading, null when they could not be loaded. */
  protected readonly newest = toSignal(
    inject(PropertyService)
      .search({ sort: 'Newest' })
      .pipe(
        map((page) => page.items.slice(0, 6)),
        catchError((error: unknown) => {
          this.error.set(describeHttpError(error));
          return of(null);
        }),
      ),
    { initialValue: undefined },
  );

  /** Opens the list with these filters already applied. */
  protected search(): void {
    const { city, type, maxPrice } = this.form.getRawValue();
    void this.router.navigate(['/properties'], {
      queryParams: { city: city || null, type: type || null, maxPrice },
    });
  }
}
