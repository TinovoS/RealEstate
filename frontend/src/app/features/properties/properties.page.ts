import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError, validationMessages } from '../../core/http/http-errors';
import { PropertyImageComponent } from './property-image.component';
import { SORT_LABELS, STATUS_LABELS, TYPE_LABELS, describeSpace, formatPrice, formatPricePerM2 } from './property-labels';
import { PROPERTY_SORTS, PROPERTY_TYPES, Page, PropertyCard, PropertySearch, PropertySort, PropertyType } from './property.models';
import { PropertyService } from './property.service';

/** Which list the page shows: the public one, or (for brokers) the properties open for offers. */
export type PropertyListKind = 'public' | 'open';

/** The property list with filters and pages of 20. Brokers can switch to the properties open for offers. */
@Component({
  selector: 'app-properties-page',
  imports: [ReactiveFormsModule, RouterLink, PropertyImageComponent],
  templateUrl: './properties.page.html',
  styleUrl: './properties.page.scss',
})
export class PropertiesPage {
  private readonly properties = inject(PropertyService);

  protected readonly types = PROPERTY_TYPES;
  protected readonly sorts = PROPERTY_SORTS;
  protected readonly typeLabels = TYPE_LABELS;
  protected readonly sortLabels = SORT_LABELS;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly formatPricePerM2 = formatPricePerM2;
  protected readonly describeSpace = describeSpace;

  private readonly session = inject(AuthService).session;
  protected readonly isBroker = computed(() => this.session()?.role === 'Broker');

  protected readonly filters = inject(FormBuilder).nonNullable.group({
    city: [''],
    municipality: [''],
    type: ['' as PropertyType | ''],
    minPrice: [null as number | null],
    maxPrice: [null as number | null],
    minAreaM2: [null as number | null],
    maxAreaM2: [null as number | null],
    minRooms: [null as number | null],
    sort: ['Newest' as PropertySort],
  });

  protected readonly kind = signal<PropertyListKind>('public');
  protected readonly page = signal(1);
  protected readonly loading = signal(false);
  protected readonly result = signal<Page<PropertyCard> | null>(null);
  protected readonly errors = signal<string[]>([]);

  /** On a phone the filters stay folded until the user opens them. */
  protected readonly filtersOpen = signal(false);

  constructor() {
    // `?tab=open` (e.g. from My offers) opens the brokers' list straight away.
    const query = inject(ActivatedRoute).snapshot.queryParamMap;
    if (this.isBroker() && query.get('tab') === 'open') {
      this.kind.set('open');
    }
    this.filters.patchValue({
      city: query.get('city') ?? '',
      type: PROPERTY_TYPES.find((type) => type === query.get('type')) ?? '',
      maxPrice: Number(query.get('maxPrice')) || null,
    });
    this.load();
  }

  /** Applies the filters from the first page. */
  protected search(): void {
    this.page.set(1);
    this.load();
  }

  protected clear(): void {
    this.filters.reset({ sort: 'Newest', type: '' });
    this.search();
  }

  protected show(kind: PropertyListKind): void {
    this.kind.set(kind);
    this.search();
  }

  protected goTo(page: number): void {
    this.page.set(page);
    this.load();
  }

  private load(): void {
    const search: PropertySearch = { ...this.filters.getRawValue(), page: this.page() };
    const request = this.kind() === 'open' ? this.properties.searchOpenForBrokers(search) : this.properties.search(search);

    this.loading.set(true);
    this.errors.set([]);
    request.subscribe({
      next: (page) => {
        this.result.set(page);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.result.set(null);
        this.errors.set(describeSearchError(error));
      },
    });
  }
}

/** A 400 lists the wrong filters; everything else gets the usual message. */
export function describeSearchError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse && error.status === 400) {
    const messages = validationMessages(error);
    return messages.length ? messages : ['Please check the filters.'];
  }
  return [describeHttpError(error)];
}
