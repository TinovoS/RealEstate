import { Component, computed, input } from '@angular/core';
import { PROPERTY_STATUSES, PropertyStatus } from './property.models';

const STAGE_LABELS: Record<PropertyStatus, string> = {
  Draft: 'Draft',
  OpenForBrokers: 'Broker offers',
  Represented: 'With a broker',
  Listed: 'Auction',
  Sold: 'Sold',
};

/** How far a sale has come, from draft to sold. */
@Component({
  selector: 'app-property-stages',
  template: `
    <ol aria-label="Stage of the sale">
      @for (stage of stages; track stage; let i = $index) {
        <li [class.done]="i <= reached()" [attr.aria-current]="i === reached() ? 'step' : null">{{ labels[stage] }}</li>
      }
    </ol>
  `,
  styles: `
    ol {
      display: grid;
      grid-template-columns: repeat(5, 1fr);
      gap: 4px;
      max-width: 560px;
      margin: 0.9rem 0 0;
      padding: 0;
      list-style: none;
    }
    li {
      padding-top: 0.35rem;
      border-top: 5px solid var(--border);
      color: var(--muted);
      font-size: 0.8rem;
      line-height: 1.25;
    }
    .done { border-top-color: var(--brand); }
    [aria-current] { color: var(--text); font-weight: 700; }
    @media (max-width: 520px) {
      li:not([aria-current]) { font-size: 0; }
      [aria-current] { white-space: nowrap; }
    }
  `,
})
export class PropertyStagesComponent {
  readonly status = input.required<PropertyStatus>();

  protected readonly stages = PROPERTY_STATUSES;
  protected readonly labels = STAGE_LABELS;
  protected readonly reached = computed(() => PROPERTY_STATUSES.indexOf(this.status()));
}
