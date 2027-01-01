import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Auction } from './auction.models';
import { AuctionsPage } from './auctions.page';

const auction = (id: string): Auction => ({
  id,
  propertyId: `property-${id}`,
  startingPrice: 100_000,
  minimumStep: 1_000,
  endsAt: new Date(Date.now() + 3 * 86_400_000).toISOString(),
});
const property = { id: 'property-a', title: 'Flat in Vračar', type: 'Apartment', city: 'Beograd', municipality: 'Vračar', images: [] };

describe('AuctionsPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function load(answer: () => void): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(AuctionsPage);
    fixture.detectChanges();
    answer();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  const auctions = () => http.expectOne((request) => request.url.endsWith('/auctions'));
  const propertyOf = (id: string) => http.expectOne((request) => request.url.endsWith(`/properties/property-${id}`));

  it('shows each auction with its property and leaves out a property that does not exist', async () => {
    const element = await load(() => {
      auctions().flush([auction('a'), auction('b')]);
      propertyOf('a').flush(property);
      propertyOf('b').flush(null, { status: 404, statusText: 'Not Found' });
    });
    expect(element.querySelectorAll('.row')).toHaveLength(1);
    expect(element.textContent).toContain('Flat in Vračar');
    expect(element.textContent).toMatch(/100\.000/);
    expect(element.querySelector('a.button')?.getAttribute('href')).toBe('/properties/property-a');
  });

  it('says that no auction is open', async () => {
    const element = await load(() => auctions().flush([]));
    expect(element.textContent).toContain('No auctions are open right now');
  });

  it('explains that the Property service is down', async () => {
    const element = await load(() => {
      auctions().flush([auction('a')]);
      propertyOf('a').flush(null, { status: 503, statusText: 'Down' });
    });
    expect(element.querySelector('.error')?.textContent).toContain('not available');
  });
});
