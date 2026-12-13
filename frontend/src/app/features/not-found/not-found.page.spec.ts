import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';

describe('NotFoundPage', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
  });

  it('is shown for an unknown address, with the address and a link home', async () => {
    const harness = await RouterTestingHarness.create('/no-such-page');
    const element = harness.fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toContain('Page not found');
    expect(element.textContent).toContain('/no-such-page');
    expect(element.querySelector('a.home-link')?.getAttribute('href')).toBe('/home');
  });
});
