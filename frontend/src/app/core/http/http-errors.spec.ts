import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { describeHttpError, validationMessages } from './http-errors';

describe('describeHttpError', () => {
  it('reports an unreachable server on status 0', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 0 }))).toContain(
      'Cannot reach the server',
    );
  });

  it.each([
    [400, 'Please check the entered data.'],
    [401, 'Your session has ended. Please sign in again.'],
    [403, 'You are not allowed to do this.'],
    [404, 'This item does not exist.'],
  ])('has a message for %i', (status, message) => {
    expect(describeHttpError(new HttpErrorResponse({ status }))).toBe(message);
  });

  it('shows the wait time on 429', () => {
    const error = new HttpErrorResponse({
      status: 429,
      headers: new HttpHeaders({ 'Retry-After': '60' }),
    });
    expect(describeHttpError(error)).toBe('Too many attempts. Try again in 60 s.');
  });

  it.each([502, 503])('reports a service that is down on %i', (status) => {
    expect(describeHttpError(new HttpErrorResponse({ status }))).toBe(
      'The service is not available right now. Try again in a moment.',
    );
  });

  it('reports a timeout on 504', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 504 }))).toBe(
      'The server took too long to answer. Try again.',
    );
  });

  it('falls back to a general message', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 500 }))).toBe(
      'Something went wrong. Please try again.',
    );
    expect(describeHttpError(new Error('boom'))).toBe('Something went wrong. Please try again.');
  });
});

describe('validationMessages', () => {
  it('lists the messages of every field', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { Password: ['Too short.', 'Needs a digit.'], Email: ['Invalid.'] } },
    });
    expect(validationMessages(error)).toEqual(['Too short.', 'Needs a digit.', 'Invalid.']);
  });

  it('is empty without field errors', () => {
    expect(validationMessages(new HttpErrorResponse({ status: 400, error: null }))).toEqual([]);
  });
});
