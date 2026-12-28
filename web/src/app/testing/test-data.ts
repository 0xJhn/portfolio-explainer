import { ClientSummary } from '../core/models/client.models';
import { InstrumentHistory, MarketHistory } from '../core/models/market.models';
import {
  AttributionReport,
  BookOverview,
  ClientResult,
  Explanation,
  HoldingContribution,
  MonthResult,
} from '../core/models/report.models';

/** Small answers of the API: two clients, three months and three instruments. */

export const clients: ClientSummary[] = [
  { id: 'a', name: 'Client A' },
  { id: 'b', name: 'Client B' },
];

function instrument(id: string, name: string, monthReturns: number[]): InstrumentHistory {
  return {
    id,
    name,
    assetClass: id === 'BTC' ? 'Crypto' : 'Stock',
    currency: 'EUR',
    invented: id !== 'BTC',
    startPrice: 100,
    prices: monthReturns.map((r) => 100 + r),
    monthReturns,
    yearReturns: monthReturns.map(() => null),
  };
}

export const market: MarketHistory = {
  months: [
    { id: '2025-12', start: '2025-11-30', end: '2025-12-31' },
    { id: '2026-01', start: '2025-12-31', end: '2026-01-31' },
    { id: '2026-02', start: '2026-01-31', end: '2026-02-28' },
  ],
  instruments: [
    instrument('BTC', 'Bitcoin', [10, 5, -21]),
    instrument('ASML', 'ASML', [1, -3, 9]),
    instrument('SHELL', 'Shell', [2, 4, -4]),
  ],
};

function holding(name: string, change: number, contributionPoints: number): HoldingContribution {
  return {
    instrumentId: name.toUpperCase(),
    name,
    assetClass: 'Stock',
    startValue: 50_000,
    endValue: 50_000 + change,
    change,
    returnPercent: change / 500,
    contributionPoints,
    priceEffect: change - 100,
    currencyEffect: 100,
  };
}

/** Coin takes 4 points off and Fund adds 1, so the bridge runs from 0 to −4 and back to −3. */
export const report: AttributionReport = {
  clientId: 'a',
  clientName: 'Client A',
  baseCurrency: 'EUR',
  startDate: '2026-01-31',
  endDate: '2026-02-28',
  startValue: 100_000,
  endValue: 97_000,
  change: -3_000,
  returnPercent: -3,
  contributions: [holding('Fund', 1_000, 1), holding('Coin', -4_000, -4)],
};

export const explanation: Explanation = {
  text: 'Coin fell and Fund rose.',
  source: 'template',
  fallback: null,
  rejectedFigures: [],
};

export const history: MonthResult[] = [
  { month: '2025-12', startValue: 90_000, endValue: 95_000, returnPercent: 5.6 },
  { month: '2026-01', startValue: 95_000, endValue: 100_000, returnPercent: 5.3 },
  { month: '2026-02', startValue: 100_000, endValue: 97_000, returnPercent: -3 },
];

function result(clientId: string, name: string, value: number, percent: number): ClientResult {
  return {
    clientId,
    name,
    value,
    change: (value * percent) / 100,
    returnPercent: percent,
    mover: { instrumentId: 'BTC', name: 'Bitcoin', contributionPoints: percent },
    allocation: [{ assetClass: 'Crypto', percent: 100 }],
    trend: [1, 2, 3],
  };
}

export const overview: BookOverview = {
  month: '2026-02',
  value: 300_000,
  change: -3_000,
  returnPercent: -1,
  allocation: [{ assetClass: 'Crypto', percent: 100 }],
  clients: [result('a', 'Client A', 100_000, 2), result('b', 'Client B', 200_000, -5)],
};
