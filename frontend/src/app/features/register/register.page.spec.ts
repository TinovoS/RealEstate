import { HttpErrorResponse } from '@angular/common/http';
import { describeRegisterError } from './register.page';

describe('describeRegisterError', () => {
  it('lists the field errors from a 400 validation problem', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: {
          Password: ['Passwords must be at least 8 characters.', 'Passwords must have a digit.'],
          Email: ['The Email field is not a valid e-mail address.'],
        },
      },
    });

    expect(describeRegisterError(error)).toEqual([
      'Passwords must be at least 8 characters.',
      'Passwords must have a digit.',
      'The Email field is not a valid e-mail address.',
    ]);
  });

  it('shows the conflict title on 409', () => {
    const error = new HttpErrorResponse({ status: 409, error: { title: 'Email is already taken.' } });
    expect(describeRegisterError(error)).toEqual(['Email is already taken.']);
  });

  it('falls back to the shared messages for other statuses', () => {
    expect(describeRegisterError(new HttpErrorResponse({ status: 0 }))[0]).toContain(
      'Cannot reach the server',
    );
  });
});
