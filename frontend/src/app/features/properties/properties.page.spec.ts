import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Session } from '../../core/auth/auth.models';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { PropertiesPage } from './properties.page';
import { Page, PropertyCard } from './property.models';

const card: PropertyCard = {
  id: 'p1',
  status: 'Represented',
  title: 'Stan sa slikama na Vračaru',
  type: 'Apartment',
  city: 'Beograd',
  municipality: 'Vračar',
  areaM2: 58,
  rooms: 2,
  floor: 2,
  totalFloors: 4,
  price: 175000,
  coverImageUrl: null,
  imageCount: 0,
  cadastreVerified: true,
};

const page = (items: PropertyCard[]): Page<PropertyCard> => ({
  items,
  page: 1,
  pageSize: 20,
  totalCount: items.length,
  totalPages: items.length ? 1 : 0,
});

function signIn(role: string): void {
  const session: Session = {
    accessToken: 'token',
    expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
    userId: 'u1',
    email: 'user@test.local',
    firstName: 'Test',
    lastName: 'User',
    role,
  };
  localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
}

describe('PropertiesPage', () => {
  let http: HttpTestingController;

  function render() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PropertiesPage);
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('shows the cards with place, space, price and the cadastre badge', async () => {
    signIn('Buyer');
    const fixture = render();

    http.expectOne((request) => request.url.endsWith('/properties')).flush(page([card]));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Stan sa slikama na Vračaru');
    expect(text).toContain('Beograd, Vračar');
    expect(text).toContain('2 rooms · 58 m² · floor 2/4');
    expect(text).toContain('175.000');
    expect(text).toContain('1 property');
    expect(text).toContain('Cadastre checked');
  });

  it('shows the wrong filters from a 400', async () => {
    signIn('Buyer');
    const fixture = render();

    http
      .expectOne((request) => request.url.endsWith('/properties'))
      .flush({ errors: { MaxPrice: ['MaxPrice must not be lower than MinPrice.'] } }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.error')?.textContent).toContain('MaxPrice must not be lower');
  });

  it('lets only brokers switch to the properties open for offers', async () => {
    signIn('Broker');
    const fixture = render();
    http.expectOne((request) => request.url.endsWith('/properties')).flush(page([]));
    await fixture.whenStable();
    fixture.detectChanges();

    const tabs = (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('[role=tab]');
    expect(tabs.length).toBe(2);
    tabs[1].click();

    http.expectOne((request) => request.url.endsWith('/properties/open-for-brokers')).flush(page([]));
  });

  it('shows no tabs to a buyer', async () => {
    signIn('Buyer');
    const fixture = render();
    http.expectOne((request) => request.url.endsWith('/properties')).flush(page([]));
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelectorAll('[role=tab]').length).toBe(0);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No properties match');
  });
});
