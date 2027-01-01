import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { Sale } from './sale.models';
import { SalePage } from './sale.page';

const waiting: Sale = {
  id: 's1',
  auctionId: 'a1',
  propertyId: 'p1',
  brokerId: 'broker',
  buyerId: 'buyer',
  amount: 205_000,
  createdAt: '2027-01-01T12:00:00Z',
  status: 'WaitingForAnswers',
  brokerAccepted: false,
  buyerAccepted: false,
  brokerOutcome: null,
  buyerOutcome: null,
};
const agreed: Sale = { ...waiting, status: 'Agreed', brokerAccepted: true, buyerAccepted: true };

describe('SalePage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SalePage>;
  const element = () => fixture.nativeElement as HTMLElement;
  const text = () => element().textContent!.replace(/\s+/g, ' ');
  const button = (label: string) =>
    [...element().querySelectorAll('button')].find((item) => item.textContent!.trim() === label);

  afterEach(() => {
    http.verify();
    localStorage.clear();
    vi.restoreAllMocks();
  });

  async function show(role: 'Broker' | 'Buyer', sales: Sale[]): Promise<void> {
    const session = { accessToken: 't', expiresAt: '2099-01-01T00:00:00Z', userId: role.toLowerCase(), email: 'x@example.com', firstName: 'X', lastName: 'Y', role };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 's1' }) } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SalePage);
    answerList(sales);
    await fixture.whenStable();
  }

  function answerList(sales: Sale[]): void {
    http.expectOne((call) => call.url.endsWith('/transactions')).flush(sales);
    http.match((call) => call.url.endsWith('/properties/p1')).forEach((call) => call.flush({ title: 'Flat in Vračar' }));
    http.match((call) => call.url.includes('/users/')).forEach((call) => call.flush({ firstName: 'Petar', lastName: 'Ilić' }));
  }

  it('asks the chosen buyer and sends the Yes', async () => {
    await show('Buyer', [waiting]);
    expect(text()).toContain('Flat in Vračar');
    expect(text()).toContain('Petar Ilić chose you as the buyer');

    button('Yes, exchange contacts')!.click();
    http.expectOne((call) => call.method === 'POST' && call.url.endsWith('/transactions/s1/accept')).flush({ ...waiting, buyerAccepted: true });
    await fixture.whenStable();

    expect(text()).toContain('Petar Ilić has not answered yet');
    expect(button('Yes, exchange contacts')).toBeUndefined();
    expect(button('No')).toBeDefined();
  });

  it('sends the No only after a confirmation, and lets the broker choose again', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    await show('Broker', [waiting]);
    button('No')!.click();
    confirm.mockReturnValue(true);
    button('No')!.click();
    http.expectOne((call) => call.url.endsWith('/transactions/s1/decline')).flush({ ...waiting, status: 'Declined' });
    await fixture.whenStable();

    expect(element().querySelector('section a')?.getAttribute('href')).toBe('/my-listings/p1/buyers');
  });

  it('sends the result of the sale as JSON and marks my answer', async () => {
    await show('Buyer', [{ ...agreed, brokerOutcome: 'Sold' }]);
    expect(text()).toContain('Petar Ilić answered: Yes, it is sold');

    button('Still in progress')!.click();
    const call = http.expectOne((request) => request.url.endsWith('/transactions/s1/outcome'));
    expect(call.request.body).toBe('"InProgress"');
    expect(call.request.headers.get('Content-Type')).toBe('application/json');
    call.flush({ ...agreed, brokerOutcome: 'Sold', buyerOutcome: 'InProgress' });
    await fixture.whenStable();

    expect(button('Still in progress')!.getAttribute('aria-pressed')).toBe('true');
    expect(button('Yes, it is sold')!.getAttribute('aria-pressed')).toBe('false');
  });

  it('asks before it reports a sale', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    await show('Broker', [agreed]);
    button('Yes, it is sold')!.click();
    button('No, it failed')!.click();
    expect(window.confirm).toHaveBeenCalledTimes(2);
  });

  it('keeps the reason and loads the sale again when the other side was faster', async () => {
    await show('Buyer', [waiting]);
    button('Yes, exchange contacts')!.click();
    http
      .expectOne((call) => call.url.endsWith('/accept'))
      .flush({ title: 'One side already said "No".' }, { status: 409, statusText: 'Conflict' });
    answerList([{ ...waiting, status: 'Declined' }]);
    await fixture.whenStable();

    expect(element().querySelector('[role=alert]')?.textContent).toContain('already said "No"');
    expect(text()).toContain('Your contacts were not exchanged');
    expect(element().querySelector('button')).toBeNull();
  });

  it('says so when the sale is not mine', async () => {
    await show('Buyer', [{ ...waiting, id: 'another' }]);
    expect(element().querySelector('[role=alert]')?.textContent).toContain('belongs to other users');
  });
});
