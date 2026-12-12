import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { authGuard, guestGuard } from './auth.guards';
import { AuthService } from './auth.service';

const runGuard = (guard: typeof authGuard) =>
  TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
  );

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  function signIn(): void {
    TestBed.inject(AuthService).login({ email: 'a@example.com', password: 'x' }).subscribe();
    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.apiUrl}/auth/login`)
      .flush({
        accessToken: 't',
        expiresAt: new Date(Date.now() + 60_000).toISOString(),
        userId: 'u',
        email: 'a@example.com',
        firstName: 'A',
        lastName: 'B',
        role: 'Buyer',
        createdAt: new Date().toISOString(),
      });
  }

  it('authGuard sends guests to /login', () => {
    const result = runGuard(authGuard);
    expect(result instanceof UrlTree && result.toString()).toBe('/login');
  });

  it('authGuard lets signed-in users through', () => {
    signIn();
    expect(runGuard(authGuard)).toBe(true);
  });

  it('guestGuard sends signed-in users to /home', () => {
    signIn();
    const result = runGuard(guestGuard);
    expect(result instanceof UrlTree && result.toString()).toBe('/home');
  });

  it('guestGuard lets guests through', () => {
    expect(runGuard(guestGuard)).toBe(true);
  });
});
