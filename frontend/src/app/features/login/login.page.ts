import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

/** Sign-in form. On success the session is stored and the user goes to the home page. */
@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.page.html',
  styleUrl: './login.page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigate(['/home']),
      error: (error: unknown) => {
        this.submitting.set(false);
        this.error.set(describeError(error));
      },
    });
  }
}

/** Turns a failed login call into a message for the user. */
export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }
  switch (error.status) {
    case 0:
      return 'Cannot reach the server. Is the gateway running?';
    case 400:
    case 401:
      return 'Wrong email or password.';
    case 429: {
      const seconds = error.headers.get('Retry-After');
      return seconds
        ? `Too many attempts. Try again in ${seconds} s.`
        : 'Too many attempts. Try again later.';
    }
    // 502 and 503 come from the gateway when the service behind it is down.
    case 502:
    case 503:
      return 'The service is not available right now. Try again in a moment.';
    case 504:
      return 'The server took too long to answer. Try again.';
    default:
      return 'Something went wrong. Please try again.';
  }
}
