import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AuctionBuyersPage } from './auction-buyers.page';
import { AuctionBuyer, Sale } from './sale.models';

const PAST = '2020-01-01T00:00:00Z';
const buyers: AuctionBuyer[] = [
  { bidId: 'b2', buyerId: 'ana', amount: 205_000, placedAt: PAST },
  { bidId: 'b1', buyerId: 'petar', amount: 202_000, placedAt: PAST },
];
const sale = (status: Sale['status'], auctionId = 'a1') => ({ id: 's1', auctionId, buyerId: 'ana', amount: 205_000, status }) as Sale;

describe('AuctionBuyersPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<AuctionBuyersPage>;
  const element = () => fixture.nativeElement as HTMLElement;
  const buttons = () => [...element().querySelectorAll('button')].map((item) => item.textContent!.trim());

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  async function show(endsAt: string, sales: Sale[] = [], list = buyers): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'p1' }) } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AuctionBuyersPage);
    http.expectOne((call) => call.url.endsWith('/auctions/property/p1')).flush({ id: 'a1', propertyId: 'p1', endsAt });
    http.expectOne((call) => call.url.endsWith('/auctions/a1/buyers')).flush(list);
    http.expectOne((call) => call.url.endsWith('/transactions')).flush(sales);
    http.match((call) => call.url.endsWith('/users/ana')).forEach((call) => call.flush({ firstName: 'Ana', lastName: 'Ilić' }));
    http.match((call) => call.url.endsWith('/users/petar')).forEach((call) => call.flush('', { status: 503, statusText: 'Down' }));
    await fixture.whenStable();
  }

  it('lets the broker choose a lower bid and opens the sale', async () => {
    await show(PAST);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    expect([...element().querySelectorAll('h2')].map((item) => item.textContent)).toEqual(['Ana Ilić', 'Buyer']);

    element().querySelectorAll<HTMLButtonElement>('li button')[1].click();
    http.expectOne((call) => call.method === 'POST' && call.url.endsWith('/bids/b1/choose')).flush(sale('WaitingForAnswers'));
    expect(navigate).toHaveBeenCalledWith(['/sales', 's1']);
  });

  it('offers no choice while the auction is open', async () => {
    await show('2099-01-01T00:00:00Z');
    expect(buttons()).toEqual([]);
    expect(element().querySelectorAll('li')).toHaveLength(2);
  });

  it('offers no choice when a buyer is chosen, and links to the sale', async () => {
    await show(PAST, [sale('Agreed')]);
    expect(buttons()).toEqual([]);
    expect(element().querySelector('.success a')?.getAttribute('href')).toBe('/sales/s1');
  });

  it('marks a buyer after a No and lets the broker choose again', async () => {
    await show(PAST, [sale('Declined')]);
    expect(element().querySelector('li')?.textContent).toContain('said No before');
    expect(buttons()).toEqual(['Choose this buyer', 'Choose this buyer', 'End without a sale']);
  });

  it('ignores the sales of other auctions', async () => {
    await show(PAST, [sale('Failed', 'an-older-auction')]);
    expect(buttons()).toHaveLength(3);
  });

  it('ends the auction without a sale after a confirmation', async () => {
    await show(PAST);
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    [...element().querySelectorAll('button')].at(-1)!.click();
    http.expectOne((call) => call.url.endsWith('/auctions/a1/end-without-sale')).flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();
    expect(buttons()).toEqual([]);
    expect(element().querySelector('[role=status]')?.textContent).toContain('ended without a sale');
  });

  it('has nothing to choose without bids', async () => {
    await show(PAST, [], []);
    expect(buttons()).toEqual([]);
    expect(element().textContent).toContain('Nobody has placed a bid');
  });
});
