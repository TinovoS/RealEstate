import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { UserService } from './user.service';

const userId = '11111111-1111-1111-1111-111111111111';

describe('UserService', () => {
  let http: HttpTestingController;
  let users: UserService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    users = TestBed.inject(UserService);
  });

  afterEach(() => http.verify());

  it('sends the new name with PATCH to the user', () => {
    users.updateProfile(userId, { firstName: 'Ana', lastName: 'Petrovic' }).subscribe();

    const request = http.expectOne(`${environment.apiUrl}/users/${userId}`);
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ firstName: 'Ana', lastName: 'Petrovic' });
    request.flush({ id: userId, firstName: 'Ana', lastName: 'Petrovic', role: 'Buyer' });
  });

  it('sends the current and the new password with PUT', () => {
    users.changePassword(userId, { currentPassword: 'Old-Pass-1', newPassword: 'New-Pass-1' }).subscribe();

    const request = http.expectOne(`${environment.apiUrl}/users/${userId}/password`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ currentPassword: 'Old-Pass-1', newPassword: 'New-Pass-1' });
    request.flush(null, { status: 204, statusText: 'No Content' });
  });
});
