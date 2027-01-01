import { Component, effect, inject, input, signal } from '@angular/core';
import { PropertyService } from './property.service';

/**
 * Shows a property image. It loads the file through HttpClient (so the token goes along for drafts)
 * and shows it from a local object URL, which it frees again when the image changes or the component goes away.
 */
@Component({
  selector: 'app-property-image',
  template: `
    @if (src(); as source) {
      <img [src]="source" [alt]="alt()" />
    } @else if (failed()) {
      <div class="placeholder" role="img" [attr.aria-label]="alt()">Image not available</div>
    } @else {
      <div class="placeholder" aria-hidden="true"></div>
    }
  `,
  styles: `
    :host {
      display: block;
      overflow: hidden;
      background: var(--wash);
    }
    img {
      display: block;
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    .placeholder {
      display: grid;
      place-items: center;
      width: 100%;
      height: 100%;
      color: var(--muted);
      font-size: 0.85rem;
    }
  `,
})
export class PropertyImageComponent {
  private readonly properties = inject(PropertyService);

  /** The image url from the service, relative to the API base. */
  readonly url = input.required<string>();
  readonly alt = input('');

  protected readonly src = signal<string | null>(null);
  protected readonly failed = signal(false);

  constructor() {
    effect((onCleanup) => {
      const url = this.url();
      this.src.set(null);
      this.failed.set(false);

      let objectUrl: string | null = null;
      const subscription = this.properties.loadImage(url).subscribe({
        next: (blob) => {
          objectUrl = URL.createObjectURL(blob);
          this.src.set(objectUrl);
        },
        error: () => this.failed.set(true),
      });

      onCleanup(() => {
        subscription.unsubscribe();
        if (objectUrl) {
          URL.revokeObjectURL(objectUrl);
        }
      });
    });
  }
}
