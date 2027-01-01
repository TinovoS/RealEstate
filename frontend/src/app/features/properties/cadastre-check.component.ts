import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { startWith } from 'rxjs';
import { describeHttpError, validationMessages } from '../../core/http/http-errors';
import { describeActionError } from './my-properties.page';
import { CadastreCheck, CadastreCheckRequest } from './property.models';
import { PropertyService } from './property.service';

/** Largest power of attorney the service accepts (5 MB), and the formats it reads. */
export const MAX_DOCUMENT_BYTES = 5 * 1024 * 1024;
const DOCUMENT_TYPES = ['application/pdf', 'image/jpeg', 'image/png'];

/** Why a power of attorney file cannot be uploaded, or null when it can. */
export function checkDocument(file: File): string | null {
  if (!DOCUMENT_TYPES.includes(file.type)) {
    return `${file.name}: only PDF, JPEG or PNG.`;
  }
  return file.size > MAX_DOCUMENT_BYTES ? `${file.name}: larger than 5 MB.` : null;
}

/**
 * The cadastre check of one property. The representing broker fills it in while the property is Represented
 * and adds the power of attorney when the owner is not the seller; the seller only reads it.
 */
@Component({
  selector: 'app-cadastre-check',
  imports: [ReactiveFormsModule],
  template: `
    <section class="cadastre">
      <h2>
        Cadastre check
        @if (check()?.isVerified) {
          <span class="verified">Cadastre checked</span>
        }
      </h2>

      @if (loading()) {
        <p class="muted">Loading…</p>
      } @else if (editable()) {
        <form class="form" [formGroup]="form" (ngSubmit)="save()" novalidate>
          <label class="wide">
            Owner in the cadastre
            <input formControlName="ownerName" type="text" maxlength="200" />
            @if (form.controls.ownerName.touched && form.controls.ownerName.invalid) {
              <span class="field-error">Enter the owner's name.</span>
            }
          </label>
          <label class="wide">
            Encumbrances <small>(mortgage and similar; empty if none)</small>
            <textarea formControlName="encumbrances" rows="2" maxlength="2000"></textarea>
          </label>
          <label class="check"><input formControlName="isRegisteredInCadastre" type="checkbox" /> Registered in the cadastre</label>
          <label class="check"><input formControlName="ownerMatchesSeller" type="checkbox" /> The owner is the seller</label>
          @if (!matches()) {
            <label class="wide">
              Power of attorney needed <small>(from whom and why)</small>
              <textarea formControlName="powerOfAttorneyNote" rows="2" maxlength="2000"></textarea>
              @if (form.controls.powerOfAttorneyNote.touched && form.controls.powerOfAttorneyNote.invalid) {
                <span class="field-error">Write which power of attorney is needed.</span>
              }
            </label>
          }
          <label class="wide">
            Note
            <textarea formControlName="note" rows="2" maxlength="2000"></textarea>
          </label>
          <button type="submit" [disabled]="saving()">{{ saving() ? 'Saving…' : 'Save the check' }}</button>
        </form>
      } @else if (check(); as current) {
        <dl>
          <dt>Owner</dt>
          <dd>{{ current.ownerName }} {{ current.ownerMatchesSeller ? '(the seller)' : '(not the seller)' }}</dd>
          <dt>Encumbrances</dt>
          <dd>{{ current.encumbrances || 'None' }}</dd>
          <dt>Registered</dt>
          <dd>{{ current.isRegisteredInCadastre ? 'Yes' : 'No' }}</dd>
          @if (current.powerOfAttorneyNote) {
            <dt>Power of attorney</dt>
            <dd>{{ current.powerOfAttorneyNote }}</dd>
          }
          @if (current.note) {
            <dt>Note</dt>
            <dd>{{ current.note }}</dd>
          }
          <dt>Checked</dt>
          <dd>{{ formatDate(current.checkedAt) }}</dd>
        </dl>
      } @else {
        <p class="muted">The broker has not checked the cadastre yet.</p>
      }

      @if (check(); as current) {
        @if (!current.ownerMatchesSeller) {
          <div class="document">
            @if (current.powerOfAttorneyUrl) {
              <button type="button" class="secondary" (click)="openDocument(current.powerOfAttorneyUrl)">Open the power of attorney</button>
            } @else {
              <p class="muted">The power of attorney is missing, so the listing has no "Cadastre checked" badge yet.</p>
            }
            @if (editable()) {
              <label class="upload">
                <input #document type="file" accept="application/pdf,image/jpeg,image/png" [disabled]="uploading()" (change)="upload(document)" />
                {{ uploading() ? 'Uploading…' : current.powerOfAttorneyUrl ? 'Replace the power of attorney' : 'Add the power of attorney' }}
              </label>
            }
          </div>
        }
      }

      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      @for (error of errors(); track error) {
        <p class="error" role="alert">{{ error }}</p>
      }
    </section>
  `,
  styles: `
    .cadastre { max-width: 880px; margin-top: 2.5rem; padding-top: 1.75rem; border-top: 1px solid var(--border); }
    h2 { display: flex; flex-wrap: wrap; align-items: center; gap: 0.75rem; margin-bottom: 1rem; }
    form { display: grid; gap: 1rem; max-width: 640px; justify-items: start; }
    label { display: grid; gap: 0.25rem; width: 100%; font-weight: 600; }
    .check { grid-template-columns: auto 1fr; align-items: center; gap: 0.6rem; font-weight: 500; }
    small { color: var(--muted); font-weight: 400; }
    dl { display: grid; grid-template-columns: max-content 1fr; gap: 0.4rem 1.5rem; margin: 0; }
    dt { color: var(--muted); }
    dd { margin: 0; }
    .document { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; margin-top: 1rem; }
  `,
})
export class CadastreCheckComponent implements OnInit {
  private readonly properties = inject(PropertyService);

  /** The property. */
  readonly propertyId = input.required<string>();

  /** True for the representing broker while the property is Represented. */
  readonly editable = input(false);

  protected readonly formatDate = (value: string) =>
    new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
  protected readonly check = signal<CadastreCheck | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly uploading = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly message = signal('');

  protected readonly form = inject(FormBuilder).nonNullable.group({
    ownerName: ['', [Validators.required, Validators.maxLength(200)]],
    encumbrances: [''],
    isRegisteredInCadastre: [false],
    ownerMatchesSeller: [true],
    powerOfAttorneyNote: [''],
    note: [''],
  });

  private readonly matchesValue = toSignal(
    this.form.controls.ownerMatchesSeller.valueChanges.pipe(startWith(this.form.controls.ownerMatchesSeller.value)),
    { initialValue: true },
  );

  /** Whether the owner is the seller; otherwise the power of attorney note is required. */
  protected readonly matches = computed(() => this.matchesValue());

  constructor() {
    this.form.controls.ownerMatchesSeller.valueChanges.subscribe((matches) => {
      const note = this.form.controls.powerOfAttorneyNote;
      note.setValidators(matches ? [] : [Validators.required]);
      note.updateValueAndValidity();
    });
  }

  ngOnInit(): void {
    this.properties.getCadastreCheck(this.propertyId()).subscribe({
      next: (check) => this.show(check),
      error: (error: unknown) => {
        this.loading.set(false);
        // 404: the broker has not checked yet, which is not an error.
        if (!(error instanceof HttpErrorResponse && error.status === 404)) {
          this.errors.set([describeHttpError(error)]);
        }
      },
    });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errors.set([]);
    this.message.set('');
    this.properties.recordCadastreCheck(this.propertyId(), toCadastreRequest(this.form.getRawValue())).subscribe({
      next: (check) => {
        this.saving.set(false);
        this.show(check);
        this.message.set(check.isVerified ? 'Saved. The listing shows "Cadastre checked".' : 'Saved. Add the power of attorney.');
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(describeCadastreError(error));
      },
    });
  }

  protected upload(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    const problem = checkDocument(file);
    if (problem) {
      this.errors.set([problem]);
      return;
    }

    this.uploading.set(true);
    this.errors.set([]);
    this.message.set('');
    this.properties.uploadPowerOfAttorney(this.propertyId(), file).subscribe({
      next: (check) => {
        this.uploading.set(false);
        this.show(check);
        this.message.set('Power of attorney saved. The listing shows "Cadastre checked".');
      },
      error: (error: unknown) => {
        this.uploading.set(false);
        this.errors.set(describeCadastreError(error));
      },
    });
  }

  /** The file needs the token, so it is loaded as a Blob and opened from memory. */
  protected openDocument(url: string): void {
    this.properties.loadImage(url).subscribe({
      next: (blob) => window.open(URL.createObjectURL(blob), '_blank', 'noopener'),
      error: (error: unknown) => this.errors.set([describeHttpError(error)]),
    });
  }

  private show(check: CadastreCheck): void {
    this.check.set(check);
    this.loading.set(false);
    this.form.patchValue({ ...check, powerOfAttorneyNote: check.powerOfAttorneyNote ?? '' });
  }
}

/** The form as the service expects it: trimmed text, and no power of attorney note when the owner is the seller. */
export function toCadastreRequest(value: CadastreCheckRequest): CadastreCheckRequest {
  return {
    ownerName: value.ownerName.trim(),
    encumbrances: value.encumbrances.trim(),
    isRegisteredInCadastre: value.isRegisteredInCadastre,
    note: value.note.trim(),
    ownerMatchesSeller: value.ownerMatchesSeller,
    powerOfAttorneyNote: value.ownerMatchesSeller ? null : (value.powerOfAttorneyNote ?? '').trim(),
  };
}

/** 400 lists the broken rules by field; the rest as for the other property actions (404, 409 and so on). */
export function describeCadastreError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse && error.status === 400) {
    const messages = validationMessages(error);
    return messages.length ? messages : ['Please check the entered data.'];
  }
  return [describeActionError(error)];
}
