import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { USER_ROLES, UserRole } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { describeError } from '../login/login.page';

/** Sign-up form. On success the new user is signed in and goes to the home page. */
@Component({
  selector: 'app-register-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.page.html',
  styleUrl: '../login/login.page.scss',
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly roles = USER_ROLES;
  protected readonly roleLabels: Record<UserRole, string> = {
    Buyer: 'Buy a property (Buyer)',
    Seller: 'Sell a property (Seller)',
    Broker: 'Broker deals (Broker)',
  };

  protected readonly form = inject(FormBuilder).nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', Validators.required],
    role: ['Buyer' as UserRole, Validators.required],
  });

  protected readonly submitting = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errors.set([]);

    this.auth.register(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigate(['/home']),
      error: (error: unknown) => {
        this.submitting.set(false);
        this.errors.set(describeRegisterError(error));
      },
    });
  }
}

/**
 * Turns a failed sign-up into messages for the user.
 * 400 carries ValidationProblemDetails (`errors` per field, e.g. password rules); 409 means the email is taken.
 */
export function describeRegisterError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 400) {
      const fieldErrors = (error.error?.errors ?? {}) as Record<string, string[]>;
      const messages = Object.values(fieldErrors).flat();
      return messages.length ? messages : ['Please check the entered data.'];
    }
    if (error.status === 409) {
      return [error.error?.title ?? 'An account with this email already exists.'];
    }
  }
  return [describeError(error)];
}
