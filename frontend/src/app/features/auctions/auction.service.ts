import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Auction, AuctionBid, OpenAuctionRequest } from './auction.models';

/** Calls to the Sales service through the gateway. The interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class AuctionService {
  private readonly http = inject(HttpClient);
  private readonly auctions = `${environment.apiUrl}/auctions`;

  /** `GET /auctions`: the open auctions, the first to end first. */
  listOpen(): Observable<Auction[]> {
    return this.http.get<Auction[]>(this.auctions);
  }

  /** `GET /auctions/property/{propertyId}`: the newest auction of a property; 404 when it never had one. */
  getForProperty(propertyId: string): Observable<Auction> {
    return this.http.get<Auction>(`${this.auctions}/property/${propertyId}`);
  }

  /** `POST /auctions` (Broker): opens an auction for a property I represent. */
  open(request: OpenAuctionRequest): Observable<Auction> {
    return this.http.post<Auction>(this.auctions, request);
  }

  /** `GET /auctions/{id}/bids` (Buyer): all bids, the highest first. */
  listBids(auctionId: string): Observable<AuctionBid[]> {
    return this.http.get<AuctionBid[]>(`${this.auctions}/${auctionId}/bids`);
  }

  /** `POST /bids` (Buyer): 409 when the bid is too low or too late. */
  placeBid(auctionId: string, amount: number): Observable<AuctionBid> {
    return this.http.post<AuctionBid>(`${environment.apiUrl}/bids`, { auctionId, amount });
  }
}
