import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, concatMap, from, map, startWith } from 'rxjs';
import { describeHttpError, validationMessages } from '../../core/http/http-errors';
import { describeActionError } from './my-properties.page';
import { CadastreCheckComponent } from './cadastre-check.component';
import { PropertyImageComponent } from './property-image.component';
import { CONDITION_LABELS, HEATING_LABELS, STATUS_LABELS, TYPE_LABELS, formatPrice } from './property-labels';
import {
  BrokerProperty,
  HEATING_TYPES,
  HeatingType,
  PROPERTY_CONDITIONS,
  PROPERTY_TYPES,
  PropertyCondition,
  PropertyDetails,
  PropertyImage,
  PropertyType,
  SellerProperty,
} from './property.models';
import { PropertyService } from './property.service';

/** Largest image the service accepts (5 MB) and the most images per property. */
export const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
export const MAX_IMAGES = 10;
const IMAGE_TYPES = ['image/jpeg', 'image/png'];

/** Which fields a type has, the same rules as `PropertyDetails.Validate` in the service. */
export function fieldsFor(type: PropertyType) {
  return {
    rooms: type !== 'Land',
    floor: type === 'Apartment' || type === 'Commercial',
    totalFloors: type !== 'Land',
    building: type !== 'Land',
  };
}

/**
 * Who uses the form: the seller creates and changes a draft (`/my-properties/new`, `/my-properties/:id`);
 * the representing broker changes the listing while Represented (`/my-listings/:id`, route data `mode: 'broker'`).
 */
export type PropertyFormMode = 'seller' | 'broker';

/** Create a property or change a draft and its photos; the broker uses the same form for the listing. */
@Component({
  selector: 'app-property-form-page',
  imports: [ReactiveFormsModule, RouterLink, PropertyImageComponent, CadastreCheckComponent],
  templateUrl: './property-form.page.html',
  styleUrl: './property-form.page.scss',
})
export class PropertyFormPage {
  private readonly properties = inject(PropertyService);
  private readonly router = inject(Router);

  protected readonly types = PROPERTY_TYPES;
  protected readonly heatingTypes = HEATING_TYPES;
  protected readonly conditions = PROPERTY_CONDITIONS;
  protected readonly typeLabels = TYPE_LABELS;
  protected readonly heatingLabels = HEATING_LABELS;
  protected readonly conditionLabels = CONDITION_LABELS;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly maxImages = MAX_IMAGES;
  protected readonly formatPrice = formatPrice;

  private readonly route = inject(ActivatedRoute).snapshot;

  /** The id when changing an existing property; null when creating. */
  protected readonly id = this.route.paramMap.get('id');

  /** The broker never sees nor sends the seller's expected price. */
  protected readonly mode: PropertyFormMode = this.route.data['mode'] === 'broker' ? 'broker' : 'seller';
  protected readonly backLink = this.mode === 'broker' ? '/my-listings' : '/my-properties';
  protected readonly backLabel = this.mode === 'broker' ? 'My listings' : 'My properties';

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(120)]],
    description: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(4000)]],
    type: ['Apartment' as PropertyType, Validators.required],
    city: ['', [Validators.required, Validators.maxLength(100)]],
    municipality: ['', [Validators.required, Validators.maxLength(100)]],
    address: ['', [Validators.required, Validators.maxLength(200)]],
    areaM2: [null as number | null, [Validators.required, Validators.min(0.01)]],
    rooms: [null as number | null],
    floor: [null as number | null],
    totalFloors: [null as number | null],
    yearBuilt: [null as number | null],
    heating: [null as HeatingType | null],
    condition: [null as PropertyCondition | null],
    isFurnished: [false],
    hasElevator: [false],
    hasTerrace: [false],
    hasParking: [false],
    isRegistered: [false],
    expectedPrice: [null as number | null, [Validators.required, Validators.min(1)]],
  });

  private readonly type = toSignal(
    this.form.controls.type.valueChanges.pipe(startWith(this.form.controls.type.value)),
    { initialValue: 'Apartment' as PropertyType },
  );

  /** Which fields to show for the chosen type. */
  protected readonly show = computed(() => fieldsFor(this.type() ?? 'Apartment'));

  protected readonly property = signal<SellerProperty | BrokerProperty | null>(null);
  protected readonly images = signal<PropertyImage[]>([]);
  protected readonly loading = signal(this.id !== null);
  protected readonly saving = signal(false);
  protected readonly uploading = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly imageErrors = signal<string[]>([]);
  protected readonly message = signal('');

  /** The seller changes only a draft; the broker only while Represented. Otherwise the page only shows it. */
  protected readonly editable = computed(() => {
    if (this.id === null) {
      return true;
    }
    const property = this.property();
    return this.mode === 'broker' ? property?.status === 'Represented' : property?.status === 'Draft';
  });

  /** The cadastre check exists only once a broker represents the property. */
  protected readonly hasBroker = computed(() => {
    const status = this.property()?.status;
    return status === 'Represented' || status === 'Listed' || status === 'Sold';
  });

  /** Why the form is read-only, for the note under the status. */
  protected readonly lockedReason = computed(() =>
    this.mode === 'broker'
      ? 'You can change the listing only while you represent it and no auction is open.'
      : this.property()?.status === 'OpenForBrokers'
        ? 'It is open for brokers, so it cannot be changed.'
        : 'A broker runs this listing now; you can only look at it.',
  );

  constructor() {
    if (this.router.currentNavigation()?.extras.state?.['created']) {
      this.message.set('Saved as a draft. Now add photos, then publish it to brokers from My properties.');
    }

    if (this.mode === 'broker') {
      this.form.controls.expectedPrice.clearValidators();
      this.form.controls.expectedPrice.updateValueAndValidity();
    }

    if (this.id) {
      this.loadProperty(this.id).subscribe({
        next: (property) => {
          this.property.set(property);
          this.images.set(property.images);
          this.form.patchValue(property);
          if (!this.editable()) {
            this.form.disable();
          }
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.errors.set([describeHttpError(error)]);
        },
      });
    }
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const details = toDetails(this.form.getRawValue());
    const request: Observable<SellerProperty | BrokerProperty> =
      this.mode === 'broker'
        ? this.properties.updateListing(this.id!, { ...details, expectedPrice: null })
        : this.id
          ? this.properties.update(this.id, details)
          : this.properties.create(details);

    this.saving.set(true);
    this.errors.set([]);
    this.message.set('');
    request.subscribe({
      next: (saved) => {
        this.saving.set(false);
        if (this.id) {
          this.property.set(saved);
          this.message.set('Saved.');
        } else {
          // Photos need an id, so a new property continues on its own page.
          void this.router.navigate(['/my-properties', saved.id], { state: { created: true } });
        }
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(describeSaveError(error));
      },
    });
  }

  /** Uploads the chosen files one after another; checks type, size and count first. */
  protected upload(input: HTMLInputElement): void {
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (!this.id || files.length === 0) {
      return;
    }

    const problems = checkFiles(files, this.images().length);
    const accepted = files.filter((file) => !problems.has(file));
    this.imageErrors.set([...problems.values()]);
    if (accepted.length === 0) {
      return;
    }

    const id = this.id;
    this.uploading.set(true);
    from(accepted)
      .pipe(concatMap((file) => this.properties.uploadImage(id, file).pipe(map((image) => ({ file, image })))))
      .subscribe({
        next: ({ image }) => this.images.update((images) => [...images, image]),
        error: (error: unknown) => {
          this.uploading.set(false);
          this.imageErrors.update((messages) => [...messages, ...describeSaveError(error)]);
        },
        complete: () => this.uploading.set(false),
      });
  }

  protected makeCover(image: PropertyImage): void {
    this.changeImages(this.properties.setCover(this.id!, image.id));
  }

  /** Moves an image one place left (-1) or right (+1). */
  protected move(index: number, step: -1 | 1): void {
    const ids = this.images().map((image) => image.id);
    [ids[index], ids[index + step]] = [ids[index + step], ids[index]];
    this.changeImages(this.properties.reorderImages(this.id!, ids));
  }

  protected deleteImage(image: PropertyImage): void {
    if (!confirm('Delete this photo?')) {
      return;
    }
    this.imageErrors.set([]);
    this.properties.deleteImage(this.id!, image.id).subscribe({
      // The service picks a new cover when the cover is deleted, so read the gallery again.
      next: () => this.loadProperty(this.id!).subscribe((property) => this.images.set(property.images)),
      error: (error: unknown) => this.imageErrors.set([describeActionError(error)]),
    });
  }

  private loadProperty(id: string): Observable<SellerProperty | BrokerProperty> {
    return this.mode === 'broker' ? this.properties.getRepresented(id) : this.properties.getMine(id);
  }

  private changeImages(request: ReturnType<PropertyService['setCover']>): void {
    this.imageErrors.set([]);
    request.subscribe({
      next: (images) => this.images.set(images),
      error: (error: unknown) => this.imageErrors.set([describeActionError(error)]),
    });
  }
}

/** The form as the service expects it: fields the type does not have are sent empty. */
export function toDetails(value: ReturnType<PropertyFormPage['form']['getRawValue']>): PropertyDetails {
  const show = fieldsFor(value.type);
  return {
    ...value,
    title: value.title.trim(),
    description: value.description.trim(),
    city: value.city.trim(),
    municipality: value.municipality.trim(),
    address: value.address.trim(),
    rooms: show.rooms ? value.rooms : null,
    floor: show.floor ? value.floor : null,
    totalFloors: show.totalFloors ? value.totalFloors : null,
    yearBuilt: show.building ? value.yearBuilt : null,
    heating: show.building ? value.heating : null,
    condition: show.building ? value.condition : null,
  };
}

/** Files that cannot be uploaded, with the reason; the rest are fine. */
export function checkFiles(files: File[], existing: number): Map<File, string> {
  const problems = new Map<File, string>();
  let room = MAX_IMAGES - existing;
  for (const file of files) {
    if (!IMAGE_TYPES.includes(file.type)) {
      problems.set(file, `${file.name}: only JPEG and PNG images.`);
    } else if (file.size > MAX_IMAGE_BYTES) {
      problems.set(file, `${file.name}: larger than 5 MB.`);
    } else if (room <= 0) {
      problems.set(file, `${file.name}: a property can have at most ${MAX_IMAGES} photos.`);
    } else {
      room--;
    }
  }
  return problems;
}

/** 400 lists the broken rules by field; 409 says why the status does not allow it. */
export function describeSaveError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse && error.status === 400) {
    const messages = validationMessages(error);
    return messages.length ? messages : ['Please check the entered data.'];
  }
  return [describeActionError(error)];
}
