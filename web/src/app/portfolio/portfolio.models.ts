export interface ClientSummary {
  id: string;
  name: string;
}

export interface PriceInfo {
  origin: 'Sample' | 'CoinGecko' | 'SampleAfterFailure';
}

export interface HoldingContribution {
  instrumentId: string;
  name: string;
  assetClass: 'Stock' | 'Bond' | 'Crypto' | 'Cash';
  startValue: number;
  endValue: number;
  change: number;
  returnPercent: number;
  contributionPoints: number;
  priceEffect: number;
  currencyEffect: number;
}

export interface AttributionReport {
  clientId: string;
  clientName: string;
  baseCurrency: string;
  startDate: string;
  endDate: string;
  startValue: number;
  endValue: number;
  change: number;
  returnPercent: number;
  contributions: HoldingContribution[];
}

export interface Explanation {
  text: string;
  source: string;
  /** Why the template replaced the AI text, or null when nothing was replaced. */
  fallback: 'UnknownFigures' | 'Unavailable' | null;
  rejectedFigures: string[];
}
