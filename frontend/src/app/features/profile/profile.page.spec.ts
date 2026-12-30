import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder } from '@angular/forms';
import { describeProfileError, passwordsMatch } from './profile.page';

describe('describeProfileError', () => {
  it('lists the errors of a 400, such as a wrong current password', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { PasswordMismatch: ['Incorrect password.'] } },
    });
    expect(describeProfileError(error)).toEqual(['Incorrect password.']);
  });

  it('shows the problem title on 403', () => {
    const error = new HttpErrorResponse({
      status: 403,
      error: { title: 'You can change only your own profile.' },
    });
    expect(describeProfileError(error)).toEqual(['You can change only your own profile.']);
  });

  it('falls back to the shared messages for other statuses', () => {
    expect(describeProfileError(new HttpErrorResponse({ status: 0 }))[0]).toContain(
      'Cannot reach the server',
    );
  });
});

describe('passwordsMatch', () => {
  const group = (newPassword: string, confirmPassword: string) =>
    new FormBuilder().nonNullable.group({ newPassword, confirmPassword });

  it('passes when both passwords are the same', () => {
    expect(passwordsMatch(group('Secret-123', 'Secret-123'))).toBeNull();
  });

  it('fails when the repeated password differs', () => {
    expect(passwordsMatch(group('Secret-123', 'Secret-124'))).toEqual({ passwordsDiffer: true });
  });

  it('waits until the repeated password is typed', () => {
    expect(passwordsMatch(group('Secret-123', ''))).toBeNull();
  });
});
