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
  /** When the broker sold the property; null while it is not sold. */
  soldAt: string | null;
  /** When a sale first failed; null when none failed. */
  saleFailedAt: string | null;
}

/** How many of a broker's contracts ended in a sale (`BrokerStatsResponse`). */
export interface BrokerStats {
  brokerId: string;
  contracts: number;
  sold: number;
  /** Sold contracts as a percentage of all contracts, with one decimal. */
  conversionPercent: number;
}

/** One line about a broker's results, for the seller who compares brokers. */
export function describeStats(stats: BrokerStats): string {
  if (stats.contracts === 0) {
    return 'No contracts yet';
  }
  const contracts = stats.contracts === 1 ? 'contract' : 'contracts';
  return `Conversion ${stats.conversionPercent}% · sold ${stats.sold} of ${stats.contracts} ${contracts}`;
}
