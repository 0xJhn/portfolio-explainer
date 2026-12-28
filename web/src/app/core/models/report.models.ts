import { AssetClass } from './market.models';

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
  fallback: 'UnknownFigures' | 'WrongDirection' | 'Unavailable' | null;
  rejectedFigures: string[];
}

export interface MonthResult {
  month: string;
  startValue: number;
  endValue: number;
  returnPercent: number;
}

export interface AssetShare {
  assetClass: AssetClass;
  percent: number;
}

export interface ClientResult {
  clientId: string;
  name: string;
  value: number;
  change: number;
  returnPercent: number;
  mover: { instrumentId: string; name: string; contributionPoints: number } | null;
  allocation: AssetShare[];
  trend: number[];
}

/** All clients together in one month. */
export interface BookOverview {
  month: string;
  value: number;
  change: number;
  returnPercent: number;
  allocation: AssetShare[];
  clients: ClientResult[];
}
