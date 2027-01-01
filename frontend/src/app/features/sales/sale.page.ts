import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/http-errors';
import { UserService } from '../../core/users/user.service';
import { describeActionError } from '../properties/my-properties.page';
import { formatPrice } from '../properties/property-labels';
import { PropertyService } from '../properties/property.service';
import { Sale, SaleOutcome, describeSale, sidesOf } from './sale.models';
import { SaleService } from './sale.service';

const OUTCOME_LABELS: Record<SaleOutcome, string> = {
  Sold: 'Yes, it is sold',
  InProgress: 'Still in progress',
  Failed: 'No, it failed',
};

/** Asked before an answer that can end the sale. */
const OUTCOME_QUESTIONS: Partial<Record<SaleOutcome, string>> = {
  Sold: 'Is the property sold? When the other side confirms it too, this is final.',
  Failed: 'Did the sale fail? This ends it for both of you and cannot be undone.',
};

/** One sale: both sides say Yes or No, and later whether the sale went through. The emails link here. */
@Component({
  selector: 'app-sale-page',
  imports: [RouterLink],
  templateUrl: './sale.page.html',
  styleUrl: './sale.page.scss',
})
export class SalePage {
  private readonly sales = inject(SaleService);
  private readonly properties = inject(PropertyService);
  private readonly users = inject(UserService);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id');

  protected readonly isBroker = inject(AuthService).session()?.role === 'Broker';
  protected readonly outcomes: readonly SaleOutcome[] = ['Sold', 'InProgress', 'Failed'];
  protected readonly outcomeLabels = OUTCOME_LABELS;
  protected readonly describeSale = describeSale;
  protected readonly formatPrice = formatPrice;

  /** undefined while loading, null when it could not be loaded. */
  protected readonly sale = signal<Sale | null | undefined>(undefined);
  protected readonly title = signal('Property');
  protected readonly other = signal(this.isBroker ? 'The buyer' : 'The broker');
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  protected readonly sides = computed(() => {
    const sale = this.sale();
    return sale ? sidesOf(sale, this.isBroker) : null;
  });

  constructor() {
    this.load();
  }

  protected accept(sale: Sale): void {
    this.send(this.sales.accept(sale.id));
  }

  protected decline(sale: Sale): void {
    if (confirm('Say No? This ends the sale for both of you and cannot be undone.')) {
      this.send(this.sales.decline(sale.id));
    }
  }

  protected answer(sale: Sale, outcome: SaleOutcome): void {
    const question = OUTCOME_QUESTIONS[outcome];
    if (!question || confirm(question)) {
      this.send(this.sales.recordOutcome(sale.id, outcome));
    }
  }

  /** After a refused answer the sale loads again, because the other side probably answered first. */
  private send(call: Observable<Sale>): void {
    this.busy.set(true);
    this.error.set('');
    call.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: (sale) => this.sale.set(sale),
      error: (error: unknown) => {
        this.error.set(describeActionError(error));
        this.load();
      },
    });
  }

  private load(): void {
    this.sales.listMine().subscribe({
      next: (sales) => {
        const sale = sales.find((item) => item.id === this.id);
        if (sale) {
          this.loadNames(sale);
        } else {
          this.error.set('It does not exist, or it belongs to other users.');
        }
        this.sale.set(sale ?? null);
      },
      error: (error: unknown) => {
        if (!this.sale()) {
          this.sale.set(null);
          this.error.set(describeHttpError(error));
        }
      },
    });
  }

  /** The names come from other services. Without them the page still works. */
  private loadNames(sale: Sale): void {
    this.properties.get(sale.propertyId).subscribe({ next: (property) => this.title.set(property.title), error: () => undefined });
    this.users
      .getProfile(this.isBroker ? sale.buyerId : sale.brokerId)
      .subscribe({ next: (user) => this.other.set(`${user.firstName} ${user.lastName}`), error: () => undefined });
  }
}
