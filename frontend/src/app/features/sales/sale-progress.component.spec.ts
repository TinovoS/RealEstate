import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { SaleProgressComponent } from './sale-progress.component';

describe('SaleProgressComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<SaleProgressComponent>;
  const element = () => fixture.nativeElement as HTMLElement;

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  function show(role: string, isMine = false): void {
    const session = { accessToken: 't', expiresAt: '2099-01-01T00:00:00Z', userId: 'u1', email: 'x@example.com', firstName: 'X', lastName: 'Y', role };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SaleProgressComponent);
    fixture.componentRef.setInput('auction', { id: 'a1', propertyId: 'p1' });
    fixture.componentRef.setInput('isMine', isMine);
    fixture.detectChanges();
  }

  it('leads the chosen buyer to the sale', async () => {
    show('Buyer');
    http.expectOne((call) => call.url.endsWith('/transactions')).flush([
      { id: 's0', auctionId: 'another', status: 'Agreed' },
      { id: 's1', auctionId: 'a1', status: 'WaitingForAnswers' },
    ]);
    await fixture.whenStable();
    expect(element().querySelector('a')?.getAttribute('href')).toBe('/sales/s1');
  });

  it('tells the other buyers only that the auction has ended', async () => {
    show('Buyer');
    http.expectOne((call) => call.url.endsWith('/transactions')).flush([]);
    await fixture.whenStable();
    expect(element().textContent).toContain('The broker is choosing a buyer');
    expect(element().querySelector('a')).toBeNull();
  });

  it('leads the representing broker to the buyers', () => {
    show('Broker', true);
    expect(element().querySelector('a')?.getAttribute('href')).toBe('/my-listings/p1/buyers');
  });

  it('shows the seller the status', async () => {
    show('Seller');
    http.expectOne((call) => call.url.endsWith('/transactions/property/p1/status')).flush('Agreed');
    await fixture.whenStable();
    expect(element().textContent).toContain('agreed and exchanged contacts');
  });
});
