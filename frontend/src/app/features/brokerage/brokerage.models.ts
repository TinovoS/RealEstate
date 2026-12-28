/** Types of the Brokerage service (`/broker-offers`, `/contracts`), as the gateway returns them. */

export const OFFER_STATUSES = ['Pending', 'Accepted', 'Rejected', 'Withdrawn', 'Expired'] as const;
export type OfferStatus = (typeof OFFER_STATUSES)[number];

export const OFFER_STATUS_LABELS: Record<OfferStatus, string> = {
  Pending: 'Waiting for the seller',
  Accepted: 'Accepted',
  Rejected: 'Not chosen',
  Withdrawn: 'Withdrawn',
  Expired: 'Expired',
};

/** The body of `POST /broker-offers`. */
export interface CreateOfferRequest {
  propertyId: string;
  amount: number | null;
  message: string;
  /** ISO date and time. */
  validUntil: string | null;
}

/** A broker's own offer (`BrokerOfferResponse`). */
export interface BrokerOffer {
  id: string;
  propertyId: string;
  propertyTitle: string;
  propertyCity: string;
  amount: number;
  message: string;
  validUntil: string;
  status: OfferStatus;
  createdAt: string;
  closedAt: string | null;
}

/** An offer as the seller sees it (`SellerOfferResponse`). */
export interface SellerOffer {
  id: string;
  propertyId: string;
  brokerId: string;
  brokerName: string;
  amount: number;
  message: string;
  validUntil: string;
  status: OfferStatus;
  createdAt: string;
  closedAt: string | null;
}

/** The offers for one of the seller's properties (`PropertyOffersResponse`). */
export interface PropertyOffers {
  propertyId: string;
  propertyTitle: string;
  chosenOfferId: string | null;
  brokerChosenAt: string | null;
  /** The accepted one first, then active ones by amount, then the closed ones. */
  offers: SellerOffer[];
}

/** A representation contract (`ContractResponse`); both parties see each other's email. */
export interface Contract {
  id: string;
  propertyId: string;
  propertyTitle: string;
  offerId: string;
  sellerId: string;
  sellerEmail: string;
  brokerId: string;
  brokerEmail: string;
  agreedPrice: number;
  signedAt: string;
}
