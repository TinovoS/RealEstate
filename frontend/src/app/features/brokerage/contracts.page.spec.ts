import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Session } from '../../core/auth/auth.models';
import { SESSION_STORAGE_KEY } from '../../core/auth/auth.service';
import { environment } from '../../../environments/environment';
import { Contract } from './brokerage.models';
import { ContractsPage } from './contracts.page';

const contract = (id: string, soldAt: string | null, saleFailedAt: string | null): Contract => ({
  id,
  propertyId: `p-${id}`,
  propertyTitle: `Stan ${id}`,
  offerId: `o-${id}`,
  sellerId: 's1',
  sellerEmail: 'seller@test.local',
  brokerId: 'b1',
  brokerEmail: 'broker@test.local',
  agreedPrice: 180000,
  signedAt: '2026-12-20T12:00:00Z',
  soldAt,
  saleFailedAt,
});

describe('ContractsPage', () => {
  afterEach(() => localStorage.clear());

  it('shows the seller how each sale went', () => {
    const session: Session = {
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
      userId: 's1',
      email: 'seller@test.local',
      firstName: 'Test',
      lastName: 'Seller',
      role: 'Seller',
    };
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ContractsPage);

    http.expectOne(`${environment.apiUrl}/contracts/mine`).flush([
      contract('a', '2026-12-28T10:00:00Z', '2026-12-26T10:00:00Z'),
      contract('b', null, '2026-12-27T10:00:00Z'),
      contract('c', null, null),
    ]);
    fixture.detectChanges();
    const rows = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.row')).map((row) => row.textContent ?? '');

    expect(rows[0]).toContain('Sold 28 Dec 2026');
    expect(rows[0]).not.toContain('A sale failed');
    expect(rows[1]).toContain('A sale failed 27 Dec 2026; the broker can try again');
    expect(rows[2]).toContain('Not sold yet');
    expect(rows[0]).toContain('broker@test.local');
    http.verify();
  });
});
