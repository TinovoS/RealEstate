import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, switchMap, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse,
  Session,
} from './auth.models';

/** localStorage key for the current session. */
export const SESSION_STORAGE_KEY = 'realestate.session';

/** Signs the user in through the gateway and keeps the session (token + user) in localStorage. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessionState = signal<Session | null>(readStoredSession());

  /** The signed-in user, or null. */
  readonly session = this.sessionState.asReadonly();

  /** True while a session exists and its token has not expired. */
  readonly isLoggedIn = computed(() => isValid(this.sessionState()));

  /** Calls `POST /api/auth/login` and stores the session on success. */
  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, request).pipe(
      tap((response) => {
        const session: Session = {
          accessToken: response.accessToken,
          expiresAt: response.expiresAt,
          userId: response.userId,
          email: response.email,
          firstName: response.firstName,
          lastName: response.lastName,
          role: response.role,
        };
        localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
        this.sessionState.set(session);
      }),
    );
  }

  /** Calls `POST /api/auth/register`, then signs the new user in with the same credentials. */
  register(request: RegisterRequest): Observable<LoginResponse> {
    return this.http
      .post<RegisterResponse>(`${environment.apiUrl}/auth/register`, request)
      .pipe(switchMap(() => this.login({ email: request.email, password: request.password })));
  }

  /** Keeps the stored session in step after the user renamed themselves. */
  updateName(firstName: string, lastName: string): void {
    const session = this.sessionState();
    if (!session) {
      return;
    }
    const updated: Session = { ...session, firstName, lastName };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(updated));
    this.sessionState.set(updated);
  }

  /** Forgets the session. */
  logout(): void {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.sessionState.set(null);
  }

  /** The access token, or null when there is no valid session. */
  token(): string | null {
    const session = this.sessionState();
    return isValid(session) ? session.accessToken : null;
  }
}

function readStoredSession(): Session | null {
  try {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    const session = raw ? (JSON.parse(raw) as Session) : null;
    return isValid(session) ? session : null;
  } catch {
    return null;
  }
}

function isValid(session: Session | null): session is Session {
  return !!session && !!session.accessToken && Date.parse(session.expiresAt) > Date.now();
}
