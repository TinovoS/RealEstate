import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { BrokerageService } from './brokerage.service';

describe('BrokerageService', () => {
  let service: BrokerageService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(BrokerageService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends an offer to /broker-offers through the gateway', () => {
    const offer = { propertyId: 'p1', amount: 180000, message: 'Prodajem brzo.', validUntil: '2027-01-31T22:59:00.000Z' };

    service.createOffer(offer).subscribe();

    const request = http.expectOne(`${environment.apiUrl}/broker-offers`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(offer);
    request.flush({});
  });

  it('loads the seller view of a property and accepts an offer', () => {
    service.offersForProperty('p1').subscribe();
    http.expectOne(`${environment.apiUrl}/broker-offers/property/p1`).flush({ offers: [] });

    service.accept('o1').subscribe();
    const accept = http.expectOne(`${environment.apiUrl}/broker-offers/o1/accept`);
    expect(accept.request.method).toBe('POST');
    accept.flush({ offers: [] });
  });

  it('withdraws an offer and signs the contract with the offer id', () => {
    service.withdraw('o1').subscribe();
    expect(http.expectOne(`${environment.apiUrl}/broker-offers/o1/withdraw`).request.method).toBe('POST');

    service.signContract('o1').subscribe();
    const sign = http.expectOne(`${environment.apiUrl}/contracts`);
    expect(sign.request.method).toBe('POST');
    expect(sign.request.body).toEqual({ offerId: 'o1' });
  });

  it('reads the stats of a broker', () => {
    service.brokerStats('b1').subscribe();

    const request = http.expectOne(`${environment.apiUrl}/brokerage/brokers/b1/stats`);
    expect(request.request.method).toBe('GET');
    request.flush({ brokerId: 'b1', contracts: 0, sold: 0, conversionPercent: 0 });
  });

  it('lists my offers and my contracts', () => {
    service.listMyOffers().subscribe();
    service.listContracts().subscribe();

    http.expectOne(`${environment.apiUrl}/broker-offers/mine`).flush([]);
    http.expectOne(`${environment.apiUrl}/contracts/mine`).flush([]);
  });
});
