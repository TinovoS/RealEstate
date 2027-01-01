import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { formatDate } from '../brokerage/brokerage.service';
import { formatPrice } from '../properties/property-labels';
import { PropertyService } from '../properties/property.service';
import { Sale, describeSale } from './sale.models';
import { SaleService } from './sale.service';

/** A sale with the title of its property, which comes from another service. */
interface SaleRow {
  sale: Sale;
  title: string;
}

/** The sales of the signed-in broker or buyer, the newest first. */
@Component({
  selector: 'app-sales-page',
  imports: [RouterLink],
  template: `
    <main class="page">
      <header class="heading"><h1>Sales</h1></header>
      @if (rows(); as list) {
        <ul class="rows">
          @for (row of list; track row.sale.id) {
            <li class="row">
              <div>
                <h2><a [routerLink]="['/sales', row.sale.id]">{{ row.title }}</a></h2>
                <p class="meta">{{ isBroker ? 'You chose a buyer' : 'The broker chose you' }} on {{ formatDate(row.sale.createdAt) }}</p>
                <span class="status" [attr.data-status]="row.sale.status">{{ describeSale(row.sale, isBroker) }}</span>
              </div>
              <p class="amount">{{ formatPrice(row.sale.amount) }}</p>
            </li>
          } @empty {
            <li class="empty-list">
              {{ isBroker ? 'No sales yet. A sale starts when you choose a buyer after an auction.' : 'No sales yet. A sale shows up here when a broker chooses you after an auction.' }}
            </li>
          }
        </ul>
      } @else if (rows() === null) {
        <p class="error" role="alert">Could not load the sales. {{ error() }}</p>
      } @else {
        <p class="muted">Loading…</p>
      }
    </main>
  `,
})
export class SalesPage {
  private readonly properties = inject(PropertyService);

  protected readonly isBroker = inject(AuthService).session()?.role === 'Broker';
  protected readonly describeSale = describeSale;
  protected readonly formatDate = formatDate;
  protected readonly formatPrice = formatPrice;

  /** undefined while loading, null when they could not be loaded. */
  protected readonly rows = signal<SaleRow[] | null | undefined>(undefined);
  protected readonly error = signal('');

  constructor() {
    inject(SaleService)
      .listMine()
      .pipe(switchMap((sales) => (sales.length ? forkJoin(sales.map((sale) => this.withTitle(sale))) : of([]))))
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => {
          this.rows.set(null);
          this.error.set(describeHttpError(error));
        },
      });
  }

  /** The title only helps to recognize the sale, so a failed call does not hide the sale. */
  private withTitle(sale: Sale) {
    return this.properties.get(sale.propertyId).pipe(
      map((property) => ({ sale, title: property.title })),
      catchError(() => of({ sale, title: 'Property' })),
    );
  }
}
