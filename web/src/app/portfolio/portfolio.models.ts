export interface ClientSummary {
  id: string;
  name: string;
}

export interface HoldingInput {
  instrumentId: string;
  quantity: number;
}

export interface ClientInput {
  name: string;
  holdings: HoldingInput[];
}

export interface ClientDetails extends ClientInput {
  id: string;
}

export type AssetClass = 'Stock' | 'Bond' | 'Crypto' | 'Cash';

export interface Instrument {
  id: string;
  name: string;
  assetClass: AssetClass;
  /** What one unit cost in euros at the start of the month. */
  startPrice: number;
}

export interface Template {
  id: string;
  name: string;
}

export interface Month {
  /** For example "2026-11". */
  id: string;
  /** The last day of the month before. */
  start: string;
  end: string;
}

export interface PriceInfo {
  origin: 'Sample' | 'Real' | 'SampleAfterFailure';
}

export interface HoldingContribution {
  instrumentId: string;
  name: string;
  assetClass: AssetClass;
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
