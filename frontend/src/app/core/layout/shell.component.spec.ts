import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Session } from '../auth/auth.models';
import { SESSION_STORAGE_KEY } from '../auth/auth.service';
import { ShellComponent } from './shell.component';

@Component({ template: '<p>child page</p>' })
class ChildPage {}

const session: Session = {
  accessToken: 'token-123',
  expiresAt: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
  userId: '11111111-1111-1111-1111-111111111111',
  email: 'ana@example.com',
  firstName: 'Ana',
  lastName: 'Anic',
  role: 'Buyer',
};

describe('ShellComponent', () => {
  beforeEach(() => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          {
            path: '',
            component: ShellComponent,
            children: [
              { path: 'home', component: ChildPage },
              { path: 'profile', component: ChildPage },
            ],
          },
          { path: 'login', children: [] },
        ]),
      ],
    });
  });

  afterEach(() => localStorage.clear());

  it('shows the top bar, the user and the child page', async () => {
    const harness = await RouterTestingHarness.create('/home');
    const element = harness.fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('Ana Anic');
    expect(element.textContent).toContain('child page');
    expect(element.querySelector('nav a.active')?.textContent?.trim()).toBe('Home');
  });

  it('signs out and opens the login page', async () => {
    const harness = await RouterTestingHarness.create('/profile');

    (harness.fixture.nativeElement.querySelector('button') as HTMLButtonElement).click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/login');
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });
});
