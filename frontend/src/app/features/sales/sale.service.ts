import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuctionBuyer, Sale, SaleOutcome, SaleStatus } from './sale.models';

/** Calls to the Sales service about the time after an auction. The interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class SaleService {
  private readonly http = inject(HttpClient);
  private readonly transactions = `${environment.apiUrl}/transactions`;

  /** `GET /transactions` (Broker or Buyer): my sales, the newest first. */
  listMine(): Observable<Sale[]> {
    return this.http.get<Sale[]>(this.transactions);
  }

  /** `GET /transactions/property/{propertyId}/status` (Seller): only the status, never the price; 404 when no buyer is chosen. */
  statusForSeller(propertyId: string): Observable<SaleStatus> {
    return this.http.get<SaleStatus>(`${this.transactions}/property/${propertyId}/status`);
  }

  /** `GET /auctions/{id}/buyers` (Broker): the highest bid of each buyer, the highest first. */
  listBuyers(auctionId: string): Observable<AuctionBuyer[]> {
    return this.http.get<AuctionBuyer[]>(`${environment.apiUrl}/auctions/${auctionId}/buyers`);
  }

  /** `POST /bids/{id}/choose` (Broker): chooses the buyer of this bid. */
  choose(bidId: string): Observable<Sale> {
    return this.http.post<Sale>(`${environment.apiUrl}/bids/${bidId}/choose`, null);
  }

  /** `POST /auctions/{id}/end-without-sale` (Broker): the property can then have a new auction. */
  endWithoutSale(auctionId: string): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auctions/${auctionId}/end-without-sale`, null);
  }

  /** `POST /transactions/{id}/accept`: my "Yes". */
  accept(saleId: string): Observable<Sale> {
    return this.http.post<Sale>(`${this.transactions}/${saleId}/accept`, null);
  }

  /** `POST /transactions/{id}/decline`: my "No". */
  decline(saleId: string): Observable<Sale> {
    return this.http.post<Sale>(`${this.transactions}/${saleId}/decline`, null);
  }

  /** `POST /transactions/{id}/outcome`: did the sale go through? The body is a JSON string, which Angular sends as plain text by default. */
  recordOutcome(saleId: string, outcome: SaleOutcome): Observable<Sale> {
    return this.http.post<Sale>(`${this.transactions}/${saleId}/outcome`, JSON.stringify(outcome), {
      headers: { 'Content-Type': 'application/json' },
    });
  }
}
