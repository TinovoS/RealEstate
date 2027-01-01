/** An auction as `AuctionResponse` of the Sales service returns it. Prices are whole euros. */
export interface Auction {
  id: string;
  propertyId: string;
  startingPrice: number;
  minimumStep: number;
  endsAt: string;
}

/** Body of `POST /auctions`. */
export interface OpenAuctionRequest {
  propertyId: string;
  startingPrice: number;
  minimumStep: number;
}

/** One bid (`AuctionBidResponse`). It never says who placed it, only whether it was me. */
export interface AuctionBid {
  amount: number;
  placedAt: string;
  isMine: boolean;
}
