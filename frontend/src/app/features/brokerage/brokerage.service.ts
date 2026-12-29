import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { BrokerOffer, BrokerStats, Contract, CreateOfferRequest, PropertyOffers } from './brokerage.models';

/** Calls to the Brokerage service through the gateway. The interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class BrokerageService {
  private readonly http = inject(HttpClient);
  private readonly offers = `${environment.apiUrl}/broker-offers`;
  private readonly contracts = `${environment.apiUrl}/contracts`;

  /** `POST /broker-offers` (Broker): a new offer for a property open for brokers. */
  createOffer(request: CreateOfferRequest): Observable<BrokerOffer> {
    return this.http.post<BrokerOffer>(this.offers, request);
  }

  /** `GET /broker-offers/mine` (Broker): my offers, newest first. */
  listMyOffers(): Observable<BrokerOffer[]> {
    return this.http.get<BrokerOffer[]>(`${this.offers}/mine`);
  }

  /** `POST /broker-offers/{id}/withdraw` (Broker): take back an active offer. */
  withdraw(offerId: string): Observable<BrokerOffer> {
    return this.http.post<BrokerOffer>(`${this.offers}/${offerId}/withdraw`, null);
  }

  /** `GET /broker-offers/property/{propertyId}` (Seller): the offers for one of my properties. */
  offersForProperty(propertyId: string): Observable<PropertyOffers> {
    return this.http.get<PropertyOffers>(`${this.offers}/property/${propertyId}`);
  }

  /** `POST /broker-offers/{id}/accept` (Seller): choose this broker; the other offers are rejected. */
  accept(offerId: string): Observable<PropertyOffers> {
    return this.http.post<PropertyOffers>(`${this.offers}/${offerId}/accept`, null);
  }

  /** `POST /contracts` (Broker): confirm the accepted offer, which signs the contract. */
  signContract(offerId: string): Observable<Contract> {
    return this.http.post<Contract>(this.contracts, { offerId });
  }

  /** `GET /contracts/mine` (Seller or Broker): my contracts, newest first. */
  listContracts(): Observable<Contract[]> {
    return this.http.get<Contract[]>(`${this.contracts}/mine`);
  }

  /** `GET /brokerage/brokers/{id}/stats` (any signed-in user): the broker's contracts, sales and conversion. */
  brokerStats(brokerId: string): Observable<BrokerStats> {
    return this.http.get<BrokerStats>(`${environment.apiUrl}/brokerage/brokers/${brokerId}/stats`);
  }
}

/** A date and time as people read it, e.g. "8 Jan 2027". */
export function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
}
