import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { PropertyOffers, SellerOffer } from './brokerage.models';
import { PropertyOffersPage } from './property-offers.page';

const offer = (id: string, amount: number, status: SellerOffer['status'] = 'Pending'): SellerOffer => ({
  id,
  propertyId: 'p1',
  brokerId: `b-${id}`,
  brokerName: `Broker ${id}`,
  amount,
  message: 'Prodajem slične stanove brzo.',
  validUntil: '2027-01-31T22:59:00Z',
  status,
  createdAt: '2026-12-25T10:00:00Z',
  closedAt: null,
});

const open = (offers: SellerOffer[], chosenOfferId: string | null = null): PropertyOffers => ({
  propertyId: 'p1',
  propertyTitle: 'Stan na Vračaru',
  chosenOfferId,
  brokerChosenAt: chosenOfferId ? '2026-12-25T11:00:00Z' : null,
  offers,
});

describe('PropertyOffersPage', () => {
  let http: HttpTestingController;

  function render(data: PropertyOffers) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'p1' }) } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PropertyOffersPage);
    http.expectOne(`${environment.apiUrl}/broker-offers/property/p1`).flush(data);
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  it('shows every offer with the broker and a button to choose', () => {
    const fixture = render(open([offer('a', 190000), offer('b', 150000), offer('c', 200000, 'Withdrawn')]));
    const element: HTMLElement = fixture.nativeElement;

    expect(element.textContent).toContain('Broker a');
    expect(element.textContent).toContain('Withdrawn');
    expect(element.querySelectorAll('button').length).toBe(2); // only the waiting offers
  });

  it('accepts the chosen offer after the seller confirms', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = render(open([offer('a', 190000), offer('b', 150000)]));

    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();

    const accept = http.expectOne(`${environment.apiUrl}/broker-offers/a/accept`);
    accept.flush(open([offer('a', 190000, 'Accepted'), offer('b', 150000, 'Rejected')], 'a'));
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.textContent).toContain('Broker chosen.');
    expect(element.querySelectorAll('button').length).toBe(0);
  });

  it('does nothing when the seller cancels', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    const fixture = render(open([offer('a', 190000)]));

    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();

    http.expectNone(`${environment.apiUrl}/broker-offers/a/accept`);
  });
});
