import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { PropertyStatus, PublicProperty } from '../properties/property.models';
import { AuctionBid } from './auction.models';
import { BIDS_REFRESH_MS, PropertyAuctionComponent } from './property-auction.component';

const START = Date.parse('2027-01-01T12:00:00Z');
const auction = { id: 'a1', propertyId: 'p1', startingPrice: 100_000, minimumStep: 1_000, endsAt: '2027-01-01T12:01:00Z' };
const bid = (amount: number, isMine = false): AuctionBid => ({ amount, isMine, placedAt: '2027-01-01T11:00:00Z' });

describe('PropertyAuctionComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<PropertyAuctionComponent>;
  const element = () => fixture.nativeElement as HTMLElement;
  const button = () => element().querySelector<HTMLButtonElement>('form button')!;

  beforeEach(() => {
    vi.useFakeTimers({ now: START });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  });

  afterEach(() => {
    http.verify();
    fixture.destroy();
    localStorage.clear();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  async function pass(milliseconds = 0): Promise<void> {
    await vi.advanceTimersByTimeAsync(milliseconds);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(1);
    fixture.detectChanges();
  }

  async function show(role: string, status: PropertyStatus = 'Listed', userId = 'u1'): Promise<void> {
    const session = { accessToken: 't', expiresAt: '2030-01-01T00:00:00Z', userId, email: 'x@example.com', firstName: 'X', lastName: 'Y', role };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PropertyAuctionComponent);
    fixture.componentRef.setInput('property', { id: 'p1', status, brokerId: 'broker', price: 120_000 } as PublicProperty);
    fixture.detectChanges();
    await pass();
  }

  async function showToBuyer(bids: AuctionBid[]): Promise<void> {
    await show('Buyer');
    http.expectOne((request) => request.url.endsWith('/auctions/property/p1')).flush(auction);
    await pass();
    await answerBids(bids);
  }

  async function answerBids(bids: AuctionBid[]): Promise<void> {
    http.expectOne((request) => request.url.endsWith('/auctions/a1/bids')).flush(bids);
    await pass();
  }

  async function type(value: string): Promise<void> {
    const input = element().querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await pass();
  }

  it('suggests the starting price for the first bid', async () => {
    await showToBuyer([]);
    expect(element().querySelector('input')?.value).toBe('100000');
    expect(button().textContent).toMatch(/Bid 100\.000/);
    expect(element().querySelector('.time')?.textContent).toContain('00:01:00');
  });

  it('accepts only whole euros, at least the highest bid plus the step', async () => {
    await showToBuyer([bid(105_000), bid(100_000)]);
    for (const [value, disabled] of [['105999', true], ['106000.5', true], ['', true], ['106000', false]] as const) {
      await type(value);
      expect(button().disabled, value).toBe(disabled);
    }
  });

  it('sends the bid and shows that it is the highest', async () => {
    await showToBuyer([bid(100_000)]);
    await type('103000');
    button().click();
    const request = http.expectOne((call) => call.url.endsWith('/bids') && call.method === 'POST');
    expect(request.request.body).toEqual({ auctionId: 'a1', amount: 103_000 });
    request.flush(bid(103_000, true));
    await pass();
    await answerBids([bid(103_000, true), bid(100_000)]);
    expect(element().textContent).toContain('Your bid is the highest');
    expect(element().querySelector('input')?.value).toBe('104000');
  });

  it('keeps the reason of a refused bid while it loads the new highest bid', async () => {
    await showToBuyer([bid(100_000)]);
    button().click();
    http
      .expectOne((call) => call.method === 'POST')
      .flush({ title: 'The bid must be at least 110000 €.' }, { status: 409, statusText: 'Conflict' });
    await pass();
    await answerBids([bid(109_000), bid(100_000)]);
    expect(element().querySelector('[role=alert]')?.textContent).toContain('at least 110000');
    expect(element().querySelector('input')?.value).toBe('110000');
  });

  it('loads the bids again and says when the buyer was outbid', async () => {
    await showToBuyer([bid(100_000, true)]);
    await pass(BIDS_REFRESH_MS);
    await answerBids([bid(101_000), bid(100_000, true)]);
    expect(element().textContent).toContain('You have been outbid');
  });

  it('closes the form at the end and stops asking after one last time', async () => {
    await showToBuyer([bid(100_000)]);
    for (let i = 0; i < 6; i++) {
      await pass(BIDS_REFRESH_MS);
      await answerBids([bid(100_000)]);
    }
    http.expectOne((request) => request.url.endsWith('/transactions')).flush([]);
    expect(element().querySelector('form')).toBeNull();
    expect(element().textContent).toContain('The auction has ended');
    await pass(3 * BIDS_REFRESH_MS);
  });

  it('never asks for the bids as a seller', async () => {
    await show('Seller');
    http.expectOne((request) => request.url.endsWith('/auctions/property/p1')).flush(auction);
    await pass(BIDS_REFRESH_MS);
    expect(element().textContent).toContain('Buyers are bidding');
    expect(element().querySelector('form')).toBeNull();
  });

  it('lets the representing broker open an auction at the agreed price', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    await show('Broker', 'Represented', 'broker');
    http.expectOne((request) => request.url.endsWith('/auctions/property/p1')).flush(null, { status: 404, statusText: 'Not Found' });
    await pass();
    button().click();
    const request = http.expectOne((call) => call.url.endsWith('/auctions') && call.method === 'POST');
    expect(request.request.body).toEqual({ propertyId: 'p1', startingPrice: 120_000, minimumStep: 1_000 });
    request.flush(auction);
    await pass();
    expect(element().textContent).toContain('Ends in');
  });

  it('shows nothing and asks nothing for another broker before the auction', async () => {
    await show('Broker', 'Represented', 'someone-else');
    expect(element().textContent?.trim()).toBe('');
  });
});
