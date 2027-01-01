import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { environment } from '../../../environments/environment';
import { authGuard, guestGuard, roleGuard } from './auth.guards';
import { AuthService } from './auth.service';

const runGuard = (guard: CanActivateFn) =>
  TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, { url: '/sales/1' } as RouterStateSnapshot),
  );

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  function signIn(role = 'Buyer'): void {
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
        role,
        createdAt: new Date().toISOString(),
      });
  }

  it('authGuard sends guests to /login, which knows the page to open afterwards', () => {
    const result = runGuard(authGuard);
    expect(result instanceof UrlTree && result.toString()).toBe('/login?returnUrl=%2Fsales%2F1');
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

  it('roleGuard sends guests to /login', () => {
    const result = runGuard(roleGuard('Seller'));
    expect(result instanceof UrlTree && result.toString()).toBe('/login');
  });

  it('roleGuard lets a user with an allowed role through', () => {
    signIn('Broker');
    expect(runGuard(roleGuard('Seller', 'Broker'))).toBe(true);
  });

  it('roleGuard sends a user with another role to /home', () => {
    signIn('Buyer');
    const result = runGuard(roleGuard('Seller', 'Broker'));
    expect(result instanceof UrlTree && result.toString()).toBe('/home');
  });
});
