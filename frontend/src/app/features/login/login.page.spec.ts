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
});
