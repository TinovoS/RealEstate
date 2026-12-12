import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { authInterceptor } from './auth.interceptor';
import { LoginResponse } from './auth.models';
import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

const futureDate = () => new Date(Date.now() + 60 * 60 * 1000).toISOString();

const loginResponse = (expiresAt = futureDate()): LoginResponse => ({
  accessToken: 'token-123',
  expiresAt,
  userId: '11111111-1111-1111-1111-111111111111',
  email: 'ana@example.com',
  firstName: 'Ana',
  lastName: 'Anic',
  role: 'Buyer',
  createdAt: new Date().toISOString(),
});

describe('AuthService', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts credentials to the gateway and stores the session', () => {
    const auth = TestBed.inject(AuthService);

    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    const request = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'ana@example.com', password: 'secret' });
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush(loginResponse());

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.session()?.firstName).toBe('Ana');
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toContain('token-123');
  });

  it('registers and then signs the new user in', () => {
    const auth = TestBed.inject(AuthService);

    auth
      .register({
        email: 'ana@example.com',
        password: 'secret',
        firstName: 'Ana',
        lastName: 'Anic',
        role: 'Buyer',
      })
      .subscribe();

    const register = http.expectOne(`${environment.apiUrl}/auth/register`);
    expect(register.request.method).toBe('POST');
    expect(register.request.body.role).toBe('Buyer');
    register.flush(
      { id: 'x', email: 'ana@example.com', firstName: 'Ana', lastName: 'Anic', role: 'Buyer' },
      { status: 201, statusText: 'Created' },
    );

    const login = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(login.request.body).toEqual({ email: 'ana@example.com', password: 'secret' });
    login.flush(loginResponse());

    expect(auth.isLoggedIn()).toBe(true);
  });

  it('treats an expired token as signed out', () => {
    const auth = TestBed.inject(AuthService);

    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(loginResponse('2000-01-01T00:00:00Z'));

    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.token()).toBeNull();
  });

  it('clears the session on logout', () => {
    const auth = TestBed.inject(AuthService);
    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(loginResponse());

    auth.logout();

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('keeps the new name in the stored session', () => {
    const auth = TestBed.inject(AuthService);
    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(loginResponse());

    auth.updateName('Ana Marija', 'Petrovic');

    expect(auth.session()?.firstName).toBe('Ana Marija');
    expect(auth.session()?.accessToken).toBe('token-123');
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toContain('Petrovic');
  });

  it('adds the bearer token to gateway calls only', () => {
    const auth = TestBed.inject(AuthService);
    const client = TestBed.inject(HttpClient);
    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(loginResponse());

    client.get(`${environment.apiUrl}/users/1`).subscribe();
    client.get('https://example.com/other').subscribe();

    const gatewayCall = http.expectOne(`${environment.apiUrl}/users/1`);
    const otherCall = http.expectOne('https://example.com/other');
    expect(gatewayCall.request.headers.get('Authorization')).toBe('Bearer token-123');
    expect(otherCall.request.headers.has('Authorization')).toBe(false);
    gatewayCall.flush({});
    otherCall.flush({});
  });

  it('signs out when a gateway call returns 401', () => {
    const auth = TestBed.inject(AuthService);
    const client = TestBed.inject(HttpClient);
    auth.login({ email: 'ana@example.com', password: 'secret' }).subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(loginResponse());

    client.get(`${environment.apiUrl}/users/1`).subscribe({ error: () => undefined });
    http
      .expectOne(`${environment.apiUrl}/users/1`)
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBe(false);
  });
});
