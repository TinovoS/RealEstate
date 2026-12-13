import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { describeError } from './login.page';

describe('describeError', () => {
  it('reports wrong credentials on 401', () => {
    expect(describeError(new HttpErrorResponse({ status: 401 }))).toBe('Wrong email or password.');
  });

  it('shows the wait time on 429', () => {
    const error = new HttpErrorResponse({
      status: 429,
      headers: new HttpHeaders({ 'Retry-After': '60' }),
    });
    expect(describeError(error)).toBe('Too many attempts. Try again in 60 s.');
  });

  it('reports an unreachable server on status 0', () => {
    expect(describeError(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach the server');
  });

  it.each([502, 503])('reports a service that is down on %i', (status) => {
    expect(describeError(new HttpErrorResponse({ status }))).toBe(
      'The service is not available right now. Try again in a moment.',
    );
  });

  it('reports a timeout on 504', () => {
    expect(describeError(new HttpErrorResponse({ status: 504 }))).toBe(
      'The server took too long to answer. Try again.',
    );
  });
});
