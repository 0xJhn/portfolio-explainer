export type AssetClass = 'Stock' | 'Bond' | 'Crypto' | 'Cash';

export interface Month {
  /** For example "2026-11". */
  id: string;
  /** The last day of the month before. */
  start: string;
  end: string;
}

export interface Instrument {
  id: string;
  name: string;
  assetClass: AssetClass;
  /** What one unit cost in euros at the start of the month. */
  startPrice: number;
}

/** Prices are in euros and changes in percent. The lists line up with the months of the market. */
export interface InstrumentHistory {
  id: string;
  name: string;
  assetClass: AssetClass;
  currency: string;
  /** Made up, so never show it as a real quote. */
  invented: boolean;
  startPrice: number;
  prices: number[];
  monthReturns: number[];
  yearReturns: (number | null)[];
}

export interface MarketHistory {
  months: Month[];
  instruments: InstrumentHistory[];
}

export interface PriceInfo {
  origin: 'Sample' | 'Real' | 'SampleAfterFailure';
}
