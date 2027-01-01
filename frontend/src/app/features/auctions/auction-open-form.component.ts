import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { validationMessages } from '../../core/http/http-errors';
import { describeActionError } from '../properties/my-properties.page';
import { Auction } from './auction.models';
import { AuctionService } from './auction.service';

const PRICE_RULES = [Validators.required, Validators.min(1), Validators.max(1_000_000_000), Validators.pattern(/^\d+$/)];

/** The broker opens an auction for a property they represent. */
@Component({
  selector: 'app-auction-open-form',
  imports: [ReactiveFormsModule],
  template: `
    <h2>Open an auction</h2>
    <form [formGroup]="form" (ngSubmit)="open()">
      <label>Starting price (€) <input type="number" formControlName="startingPrice" min="1" /></label>
      <label>Smallest step between bids (€) <input type="number" formControlName="minimumStep" min="1" /></label>
      @for (problem of errors(); track problem) {
        <p class="error" role="alert">{{ problem }}</p>
      }
      <button type="submit" [disabled]="form.invalid || sending()">{{ sending() ? 'Opening…' : 'Open the auction' }}</button>
    </form>
  `,
  styles: `
    form { display: grid; gap: 0.9rem; margin-top: 0.75rem; }
    label { display: grid; gap: 0.25rem; font-weight: 600; }
    .error { margin: 0; }
  `,
})
export class AuctionOpenFormComponent implements OnInit {
  private readonly auctions = inject(AuctionService);

  readonly propertyId = input.required<string>();

  /** The price agreed with the seller, as the first suggestion. */
  readonly price = input<number | null>(null);

  /** Emits the new auction. */
  readonly opened = output<Auction>();

  protected readonly form = inject(FormBuilder).nonNullable.group({
    startingPrice: [0, PRICE_RULES],
    minimumStep: [1000, PRICE_RULES],
  });

  protected readonly sending = signal(false);
  protected readonly errors = signal<string[]>([]);

  ngOnInit(): void {
    this.form.patchValue({ startingPrice: Math.round(this.price() ?? 0) });
  }

  protected open(): void {
    if (!confirm('Open the auction? You cannot change the prices or stop it afterwards.')) {
      return;
    }
    this.sending.set(true);
    this.errors.set([]);
    this.auctions.open({ propertyId: this.propertyId(), ...this.form.getRawValue() }).subscribe({
      next: (auction) => this.opened.emit(auction),
      error: (error: unknown) => {
        this.sending.set(false);
        const messages = error instanceof HttpErrorResponse && error.status === 400 ? validationMessages(error) : [];
        this.errors.set(messages.length ? messages : [describeActionError(error)]);
      },
    });
  }
}
