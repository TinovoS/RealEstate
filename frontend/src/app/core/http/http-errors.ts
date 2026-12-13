import { HttpErrorResponse } from '@angular/common/http';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

/**
 * Turns a failed call to the gateway into one message for the user.
 * Pages handle their own cases first (field errors on 400, a taken email on 409, ...)
 * and use this for everything else.
 */
export function describeHttpError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return GENERIC_MESSAGE;
  }
  switch (error.status) {
    case 0:
      return 'Cannot reach the server. Is the gateway running?';
    case 400:
      return 'Please check the entered data.';
    // The interceptor already signs the user out and opens the login page.
    case 401:
      return 'Your session has ended. Please sign in again.';
    case 403:
      return 'You are not allowed to do this.';
    case 404:
      return 'This item does not exist.';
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
      return GENERIC_MESSAGE;
  }
}

/**
 * Messages from a 400 ValidationProblemDetails body (`errors` per field, as ASP.NET sends them),
 * for example the password rules. Empty when the body has no field errors.
 */
export function validationMessages(error: HttpErrorResponse): string[] {
  const fieldErrors = (error.error?.errors ?? {}) as Record<string, string[]>;
  return Object.values(fieldErrors).flat();
}
