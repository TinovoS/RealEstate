import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { BrokerStats, PropertyOffers, SellerOffer, describeStats } from './brokerage.models';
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
    for (const request of http.match((r) => r.url.includes('/brokerage/brokers/'))) {
      const brokerId = request.request.url.split('/brokers/')[1].split('/')[0];
      request.flush(stats[brokerId] ?? { brokerId, contracts: 0, sold: 0, conversionPercent: 0 });
    }
    fixture.detectChanges();
    return fixture;
  }

  let stats: Record<string, BrokerStats> = {};
  beforeEach(() => (stats = {}));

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

  it("shows each broker's conversion next to the offer, once per broker", () => {
    stats = { 'b-a': { brokerId: 'b-a', contracts: 4, sold: 1, conversionPercent: 25 } };
    const fixture = render(open([offer('a', 190000), offer('b', 150000)]));
    const element: HTMLElement = fixture.nativeElement;

    expect(element.textContent).toContain('Conversion 25% · sold 1 of 4 contracts');
    expect(element.textContent).toContain('No contracts yet');
  });

  it('still shows the offers when the stats do not load', () => {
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
    http.expectOne(`${environment.apiUrl}/broker-offers/property/p1`).flush(open([offer('a', 190000)]));
    http.expectOne(`${environment.apiUrl}/brokerage/brokers/b-a/stats`).flush({}, { status: 503, statusText: 'Unavailable' });
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.textContent).toContain('Broker a');
    expect(element.querySelector('.broker-stats')).toBeNull();
    expect(element.querySelector('[role=alert]')).toBeNull();
  });

  it('describes a broker in one line', () => {
    expect(describeStats({ brokerId: 'b', contracts: 1, sold: 1, conversionPercent: 100 })).toBe('Conversion 100% · sold 1 of 1 contract');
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
