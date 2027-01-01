/** How far the agreement has come (`TransactionStatus` of the Sales service). */
export type SaleStatus = 'WaitingForAnswers' | 'Agreed' | 'Declined' | 'Sold' | 'Failed';

/** One side's answer to "Did the sale go through?". */
export type SaleOutcome = 'Sold' | 'InProgress' | 'Failed';

/** The agreement between a broker and the chosen buyer (`TransactionResponse`). Sellers never get it. */
export interface Sale {
  id: string;
  auctionId: string;
  propertyId: string;
  brokerId: string;
  buyerId: string;
  amount: number;
  createdAt: string;
  status: SaleStatus;
  brokerAccepted: boolean;
  buyerAccepted: boolean;
  brokerOutcome: SaleOutcome | null;
  buyerOutcome: SaleOutcome | null;
}

/** The highest bid of one buyer, as the broker sees it (`AuctionBuyerResponse`). */
export interface AuctionBuyer {
  bidId: string;
  buyerId: string;
  amount: number;
  placedAt: string;
}

/** The answers of one side. */
export interface SaleSide {
  accepted: boolean;
  outcome: SaleOutcome | null;
}

/** My answers and the other side's answers. */
export function sidesOf(sale: Sale, isBroker: boolean): { mine: SaleSide; theirs: SaleSide } {
  const broker = { accepted: sale.brokerAccepted, outcome: sale.brokerOutcome };
  const buyer = { accepted: sale.buyerAccepted, outcome: sale.buyerOutcome };
  return isBroker ? { mine: broker, theirs: buyer } : { mine: buyer, theirs: broker };
}

/** The state of a sale in a few words, for the one who reads it. */
export function describeSale(sale: Sale, isBroker: boolean): string {
  const { mine } = sidesOf(sale, isBroker);
  switch (sale.status) {
    case 'WaitingForAnswers':
      return mine.accepted ? 'Waiting for the other side' : 'Your answer is needed';
    case 'Agreed':
      return mine.outcome === 'Sold' ? 'Waiting for the other side' : 'Contacts exchanged';
    case 'Declined':
      return 'Declined';
    case 'Sold':
      return 'Sold';
    case 'Failed':
      return 'Not sold';
  }
}
