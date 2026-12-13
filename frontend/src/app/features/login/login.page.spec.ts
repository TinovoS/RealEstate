import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { describeLoginError } from './login.page';

describe('describeLoginError', () => {
  it.each([400, 401])('reports wrong credentials on %i', (status) => {
    expect(describeLoginError(new HttpErrorResponse({ status }))).toBe(
      'Wrong email or password.',
    );
  });

  // Everything else comes from describeHttpError (tested in core/http).
  it('shows the wait time on 429', () => {
    const error = new HttpErrorResponse({
      status: 429,
      headers: new HttpHeaders({ 'Retry-After': '60' }),
    });
    expect(describeLoginError(error)).toBe('Too many attempts. Try again in 60 s.');
  });

  it('reports a service that is down on 503', () => {
    expect(describeLoginError(new HttpErrorResponse({ status: 503 }))).toBe(
      'The service is not available right now. Try again in a moment.',
    );
  });
});
