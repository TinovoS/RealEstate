import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { BrokerOffer, Contract } from './brokerage.models';
import { MyOffersPage } from './my-offers.page';

const offer = (id: string, status: BrokerOffer['status']): BrokerOffer => ({
  id,
  propertyId: `p-${id}`,
  propertyTitle: `Stan ${id}`,
  propertyCity: 'Beograd',
  amount: 180000,
  message: 'Prodajem slične stanove brzo.',
  validUntil: '2027-01-31T22:59:00Z',
  status,
  createdAt: '2026-12-25T10:00:00Z',
  closedAt: null,
});

const contractFor = (offerId: string): Contract => ({
  id: `c-${offerId}`,
  propertyId: `p-${offerId}`,
  propertyTitle: 'Stan',
  offerId,
  sellerId: 's1',
  sellerEmail: 'seller@test.local',
  brokerId: 'b1',
  brokerEmail: 'broker@test.local',
  agreedPrice: 180000,
  signedAt: '2026-12-25T12:00:00Z',
  soldAt: null,
  saleFailedAt: null,
});

describe('MyOffersPage', () => {
  let http: HttpTestingController;

  function render(offers: BrokerOffer[], contracts: Contract[]) {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(MyOffersPage);
    http.expectOne(`${environment.apiUrl}/broker-offers/mine`).flush(offers);
    http.expectOne(`${environment.apiUrl}/contracts/mine`).flush(contracts);
    fixture.detectChanges();
    return fixture;
  }

  const buttons = (element: HTMLElement) => Array.from(element.querySelectorAll('button')).map((button) => button.textContent?.trim());

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  it('offers to withdraw a waiting offer and to confirm an accepted one without a contract', () => {
    const fixture = render([offer('a', 'Pending'), offer('b', 'Accepted'), offer('c', 'Accepted'), offer('d', 'Rejected')], [contractFor('c')]);

    expect(buttons(fixture.nativeElement)).toEqual(['Withdraw', 'Confirm the contract']);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Contract signed');
  });

  it('signs the contract for the accepted offer, then loads the lists again', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = render([offer('b', 'Accepted')], []);

    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();

    const sign = http.expectOne(`${environment.apiUrl}/contracts`);
    expect(sign.request.body).toEqual({ offerId: 'b' });
    sign.flush(contractFor('b'));
    http.expectOne(`${environment.apiUrl}/broker-offers/mine`).flush([offer('b', 'Accepted')]);
    http.expectOne(`${environment.apiUrl}/contracts/mine`).flush([contractFor('b')]);
    fixture.detectChanges();

    expect(buttons(fixture.nativeElement)).toEqual([]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Contract signed.');
  });
});
