import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Session } from '../../core/auth/auth.models';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { HomePage } from './home.page';

const session: Session = {
  accessToken: 'token-123',
  expiresAt: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
  userId: '11111111-1111-1111-1111-111111111111',
  email: 'ana@example.com',
  firstName: 'Ana',
  lastName: 'Anic',
  role: 'Buyer',
};

describe('HomePage', () => {
  beforeEach(() => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
  });

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    localStorage.clear();
  });

  // Loads the page and answers the profile call with the given error status.
  async function loadWithError(status: number): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne((request) => request.url.endsWith(`/users/${session.userId}`))
      .flush(null, { status, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('explains that the gateway cannot be reached', async () => {
    const element = await loadWithError(0);
    expect(element.querySelector('.error')?.textContent).toContain('Cannot reach the server');
  });

  it('explains that the service behind the gateway is down', async () => {
    const element = await loadWithError(502);
    expect(element.querySelector('.error')?.textContent).toContain(
      'The service is not available right now',
    );
  });
});
