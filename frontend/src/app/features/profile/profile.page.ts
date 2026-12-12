import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { UserService } from '../../core/users/user.service';
import { describeError } from '../login/login.page';

/** Lets the signed-in user change their name and their password. */
@Component({
  selector: 'app-profile-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './profile.page.html',
  styleUrl: './profile.page.scss',
})
export class ProfilePage {
  private readonly auth = inject(AuthService);
  private readonly users = inject(UserService);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder).nonNullable;

  protected readonly session = this.auth.session;

  protected readonly nameForm = this.formBuilder.group({
    firstName: [this.session()?.firstName ?? '', [Validators.required, Validators.maxLength(100)]],
    lastName: [this.session()?.lastName ?? '', [Validators.required, Validators.maxLength(100)]],
  });

  protected readonly passwordForm = this.formBuilder.group(
    {
      currentPassword: ['', Validators.required],
      newPassword: ['', Validators.required],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  protected readonly savingName = signal(false);
  protected readonly nameMessage = signal<string | null>(null);
  protected readonly nameErrors = signal<string[]>([]);

  protected readonly savingPassword = signal(false);
  protected readonly passwordMessage = signal<string | null>(null);
  protected readonly passwordErrors = signal<string[]>([]);

  protected saveName(): void {
    const userId = this.session()?.userId;
    if (this.nameForm.invalid || !userId) {
      this.nameForm.markAllAsTouched();
      return;
    }

    this.savingName.set(true);
    this.nameMessage.set(null);
    this.nameErrors.set([]);

    this.users.updateProfile(userId, this.nameForm.getRawValue()).subscribe({
      next: (profile) => {
        this.auth.updateName(profile.firstName, profile.lastName);
        this.savingName.set(false);
        this.nameMessage.set('Your name was saved.');
      },
      error: (error: unknown) => {
        this.savingName.set(false);
        this.nameErrors.set(describeProfileError(error));
      },
    });
  }

  protected changePassword(): void {
    const userId = this.session()?.userId;
    if (this.passwordForm.invalid || !userId) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    this.savingPassword.set(true);
    this.passwordMessage.set(null);
    this.passwordErrors.set([]);

    const { currentPassword, newPassword } = this.passwordForm.getRawValue();
    this.users.changePassword(userId, { currentPassword, newPassword }).subscribe({
      next: () => {
        this.savingPassword.set(false);
        this.passwordForm.reset();
        this.passwordMessage.set('Your password was changed.');
      },
      error: (error: unknown) => {
        this.savingPassword.set(false);
        this.passwordErrors.set(describeProfileError(error));
      },
    });
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}

/** Form-level check that the new password was typed the same way twice. */
export function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const newPassword = group.get('newPassword')?.value;
  const confirmPassword = group.get('confirmPassword')?.value;
  return confirmPassword && newPassword !== confirmPassword ? { passwordsDiffer: true } : null;
}

/**
 * Turns a failed profile or password call into messages for the user.
 * 400 carries ValidationProblemDetails (`errors` per field, e.g. password rules or a wrong current password);
 * 403, 404 and 409 carry a ProblemDetails `title`.
 */
export function describeProfileError(error: unknown): string[] {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 400) {
      const fieldErrors = (error.error?.errors ?? {}) as Record<string, string[]>;
      const messages = Object.values(fieldErrors).flat();
      return messages.length ? messages : ['Please check the entered data.'];
    }
    if ([403, 404, 409].includes(error.status) && error.error?.title) {
      return [error.error.title];
    }
  }
  return [describeError(error)];
}
