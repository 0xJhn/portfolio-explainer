import { Component, computed, input, model } from '@angular/core';
import {
  direction,
  money,
  percent,
  signedMoney,
  signedNumber,
  signedPercent,
} from '../../core/format/format';
import { AttributionReport } from '../../core/models/report.models';

const TOTAL = 'total';
const STEPS = [0.1, 0.2, 0.5, 1, 2, 5, 10, 20, 50, 100];
const MAX_GRID_LINES = 5;

/**
 * Walks from zero to the portfolio's return, one holding at a time. Every bar starts where the one before
 * it ended, so together they show how the result came about.
 */
@Component({
  selector: 'app-bridge-chart',
  templateUrl: './bridge-chart.html',
  styleUrl: './bridge-chart.css',
})
export class BridgeChart {
  readonly report = input.required<AttributionReport>();
  /** The instrument that is pointed at, here or elsewhere on the page. */
  readonly highlighted = model<string | null>(null);

  /** The holdings that caused the result come first, then the ones that worked against it. */
  private readonly steps = computed(() => {
    const { contributions, returnPercent } = this.report();
    const sign = returnPercent < 0 ? 1 : -1;
    let level = 0;
    return [...contributions]
      .sort((a, b) => sign * (a.contributionPoints - b.contributionPoints))
      .map((holding) => {
        const from = level;
        level += holding.contributionPoints;
        return { holding, from, to: level };
      });
  });

  private readonly scale = computed(() => {
    const levels = [0, ...this.steps().map((s) => s.to)];
    const min = Math.min(...levels);
    const span = Math.max(...levels) - min || 1;
    return { min, span, at: (points: number) => ((points - min) / span) * 100 };
  });

  protected readonly grid = computed(() => {
    const { min, span, at } = this.scale();
    const step = STEPS.find((s) => span / s <= MAX_GRID_LINES) ?? 100;
    const lines = [];
    for (let i = Math.ceil(min / step); i * step <= min + span; i++) {
      lines.push({ at: at(i * step), zero: i === 0, label: signedNumber(i * step) });
    }
    return lines;
  });

  protected readonly bars = computed(() => {
    const { at } = this.scale();
    const { startValue, returnPercent, change } = this.report();
    const bar = (from: number, to: number) => ({
      low: at(Math.min(from, to)),
      size: Math.abs(at(to) - at(from)),
      end: at(to),
      label: signedNumber(to - from),
      direction: direction(to - from),
    });
    return [
      ...this.steps().map(({ holding, from, to }) => ({
        id: holding.instrumentId,
        ticker: holding.instrumentId === 'CASH-EUR' ? 'CASH' : holding.instrumentId,
        name: holding.name,
        details:
          `Own return ${signedPercent(holding.returnPercent)}, ` +
          `${percent((holding.startValue / startValue) * 100)} of the portfolio. ` +
          `Price ${signedMoney(holding.priceEffect)}, exchange rate ${signedMoney(holding.currencyEffect)}.`,
        ...bar(from, to),
      })),
      {
        id: TOTAL,
        ticker: 'Total',
        name: 'Whole portfolio',
        details: `${signedMoney(change)} in this month.`,
        ...bar(0, returnPercent),
      },
    ];
  });

  /** What a point is worth in euros, because "percentage point" means little to most readers. */
  protected readonly onePoint = computed(() => money(this.report().startValue / 100));

  protected readonly active = computed(() => this.bars().find((b) => b.id === this.highlighted()));
}
