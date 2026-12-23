import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { describeHttpError } from '../../core/http/http-errors';
import { PropertyImageComponent } from './property-image.component';
import { STATUS_LABELS, TYPE_LABELS, describeSpace, formatPrice } from './property-labels';
import { SellerProperty } from './property.models';
import { PropertyService } from './property.service';

/** The seller's own properties: create, change and delete drafts, and publish them to brokers. */
@Component({
  selector: 'app-my-properties-page',
  imports: [RouterLink, PropertyImageComponent],
  templateUrl: './my-properties.page.html',
  styleUrl: './my-properties.page.scss',
})
export class MyPropertiesPage {
  private readonly properties = inject(PropertyService);

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly typeLabels = TYPE_LABELS;
  protected readonly formatPrice = formatPrice;
  protected readonly describeSpace = describeSpace;

  /** undefined while loading, null when it could not be loaded. */
  protected readonly mine = signal<SellerProperty[] | null | undefined>(undefined);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busyId = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected coverOf(property: SellerProperty): string | null {
    return property.images.find((image) => image.isCover)?.url ?? null;
  }

  protected publish(property: SellerProperty): void {
    if (!confirm(`Publish "${property.title}" to brokers? After this you can no longer change it.`)) {
      return;
    }
    this.run(property, this.properties.openForBrokers(property.id), 'Published. Brokers can now send offers.');
  }

  protected remove(property: SellerProperty): void {
    if (!confirm(`Delete "${property.title}" and its photos?`)) {
      return;
    }
    this.run(property, this.properties.delete(property.id), 'Deleted.');
  }

  private run(property: SellerProperty, action: Observable<unknown>, done: string): void {
    this.busyId.set(property.id);
    this.error.set('');
    this.message.set('');
    action.subscribe({
      next: () => {
        this.busyId.set(null);
        this.message.set(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busyId.set(null);
        this.error.set(describeActionError(error));
      },
    });
  }

  private load(): void {
    this.properties.listMine().subscribe({
      next: (mine) => this.mine.set(mine),
      error: (error: unknown) => {
        this.mine.set(null);
        this.error.set(describeHttpError(error));
      },
    });
  }
}

/** 409 means the property is no longer a draft; the service says why in `detail`. */
export function describeActionError(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 409) {
    return error.error?.detail ?? error.error?.title ?? 'This is not allowed in the current status.';
  }
  return describeHttpError(error);
}
