import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ChangePasswordRequest, UpdateProfileRequest, UserProfile } from '../auth/auth.models';

/** User profiles from the Identity service (through the gateway). All calls need a valid token (added by the interceptor). */
@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);

  /** `GET /users/{id}`: the name and the role of any user, never the email. */
  getProfile(id: string): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${environment.apiUrl}/users/${id}`);
  }

  /** `PATCH /users/{id}`; Identity allows it only for the signed-in user's own id. */
  updateProfile(id: string, request: UpdateProfileRequest): Observable<UserProfile> {
    return this.http.patch<UserProfile>(`${environment.apiUrl}/users/${id}`, request);
  }

  /** `PUT /users/{id}/password`; answers 204 when the current password was right. */
  changePassword(id: string, request: ChangePasswordRequest): Observable<void> {
    return this.http.put<void>(`${environment.apiUrl}/users/${id}/password`, request);
  }
}
