import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { validationMessages } from '../../core/http/http-errors';
import { describeActionError } from '../properties/my-properties.page';
import { BrokerOffer } from './brokerage.models';
import { BrokerageService } from './brokerage.service';

/** The longest an offer may be valid, the same as `BrokerOffer.MaxValidDays` in the service. */
export const MAX_VALID_DAYS = 90;

/** A date `days` from today as `yyyy-mm-dd`, for `<input type="date">`. */
export function dateInDays(days: number, from = new Date()): string {
  const date = new Date(from);
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}

/** The broker's offer for a property open for brokers (BR-2, FE-B1); shown on the property's page. */
@Component({
  selector: 'app-offer-form',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <section class="offer-form">
      <h2>Send an offer to the seller</h2>
      @if (sent(); as offer) {
        <p class="success" role="status">
          Offer sent. You will see the seller's answer in <a routerLink="/my-offers">My offers</a>.
        </p>
      } @else {
        <p class="hint">How much do you expect to get for the seller? Only the seller sees your offer.</p>
        <form [formGroup]="form" (ngSubmit)="send()">
          <label>
            Amount (EUR)
            <input type="number" formControlName="amount" min="1" step="1000" />
          </label>
          <label>
            Valid until
            <input type="date" formControlName="validUntil" [min]="minDate" [max]="maxDate" />
          </label>
          <label class="wide">
            Message to the seller
            <textarea formControlName="message" rows="4" maxlength="2000"
              placeholder="Why you? E.g. how many similar properties you sold and how fast."></textarea>
          </label>
          @for (problem of errors(); track problem) {
            <p class="error" role="alert">{{ problem }}</p>
          }
          <button type="submit" [disabled]="sending()">{{ sending() ? 'Sending…' : 'Send offer' }}</button>
        </form>
      }
    </section>
  `,
  styles: `
    .offer-form {
      margin-top: 1.5rem;
      padding: 1rem;
      border: 1px solid var(--border);
      border-radius: 12px;
      background: var(--surface);
    }
    h2 { margin-top: 0; font-size: 1.1rem; }
    form { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; }
    label { display: grid; gap: 0.25rem; font-weight: 600; }
    .wide, .error, button { grid-column: 1 / -1; }
    .hint { margin-top: 0; }
    .error { color: var(--danger); margin: 0; }
  `,
})
export class OfferFormComponent {
  private readonly brokerage = inject(BrokerageService);

  /** The property the offer is for. */
  readonly propertyId = input.required<string>();

  /** Emits the saved offer. */
  readonly offerSent = output<BrokerOffer>();

  protected readonly minDate = dateInDays(1);
  protected readonly maxDate = dateInDays(MAX_VALID_DAYS);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    amount: [null as number | null, [Validators.required, Validators.min(1), Validators.max(1_000_000_000)]],
    validUntil: [dateInDays(30), Validators.required],
    message: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(2000)]],
  });

  protected readonly sending = signal(false);
  protected readonly sent = signal<BrokerOffer | null>(null);
  protected readonly errors = signal<string[]>([]);

  protected send(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errors.set(describeFormProblems(this.form.getRawValue()));
      return;
    }

    const value = this.form.getRawValue();
    this.sending.set(true);
    this.errors.set([]);
    this.brokerage
      .createOffer({
        propertyId: this.propertyId(),
        amount: value.amount,
        message: value.message.trim(),
        // End of the chosen day, in the user's time zone.
        validUntil: new Date(`${value.validUntil}T23:59:00`).toISOString(),
      })
      .subscribe({
        next: (offer) => {
          this.sending.set(false);
          this.sent.set(offer);
          this.offerSent.emit(offer);
        },
        error: (error: unknown) => {
          this.sending.set(false);
          this.errors.set(describeOfferError(error));
        },
      });
  }
}

/** What is wrong with the form before it is sent. */
export function describeFormProblems(value: { amount: number | null; validUntil: string; message: string }): string[] {
  const problems: string[] = [];
  if (!value.amount || value.amount <= 0) {
    problems.push('Enter the amount.');
  }
  if (!value.validUntil) {
    problems.push('Choose until when the offer is valid.');
  }
  if (value.message.trim().length < 10) {
    problems.push('Write the seller a message of at least 10 characters.');
  }
  return problems;
}

/** 400 lists the broken rules, 404 means the property is no longer open, 409 says why (e.g. an active offer exists). */
export function describeOfferError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse && error.status === 400) {
    const messages = validationMessages(error);
    return messages.length ? messages : ['Please check the offer.'];
  }
  if (error instanceof HttpErrorResponse && error.status === 404) {
    return ['This property is no longer open for offers.'];
  }
  return [describeActionError(error)];
}
