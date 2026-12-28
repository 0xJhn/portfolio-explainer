import { Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { direction, monthName, price, signedPercent } from '../../core/format/format';
import { AssetClass, InstrumentHistory } from '../../core/models/market.models';
import { Workspace } from '../../core/workspace/workspace';
import { MonthChart } from '../../shared/month-chart';
import { MonthPicker } from '../../shared/month-picker';
import { Sort, SortHeader, sorted } from '../../shared/sorting';
import { HOTTEST, HeatStrip } from './heat-strip';

const DEFAULT_INSTRUMENT = 'BTC';

/** Every instrument in every month, with one of them up close. */
@Component({
  imports: [HeatStrip, MonthChart, MonthPicker, SortHeader],
  selector: 'app-market-page',
  templateUrl: './market-page.html',
  styleUrl: './market-page.css',
})
export class MarketPage {
  private readonly router = inject(Router);
  protected readonly workspace = inject(Workspace);

  /** From the address, so a link can open the market on one instrument. */
  readonly instrument = input<string>();

  protected readonly classes: (AssetClass | 'All')[] = ['All', 'Crypto', 'Stock', 'Bond'];
  protected readonly assetClass = signal<AssetClass | 'All'>('All');
  protected readonly ranges = [1, 3, 5];
  protected readonly years = signal(5);
  protected readonly hottest = HOTTEST;

  private readonly instruments = computed(() =>
    this.workspace.market.hasValue()
      ? // Cash never moves, so it has nothing to show here.
        this.workspace.market.value().instruments.filter((i) => i.assetClass !== 'Cash')
      : [],
  );

  protected readonly selected = computed(
    () =>
      this.instruments().find((i) => i.id === this.instrument()) ??
      this.instruments().find((i) => i.id === DEFAULT_INSTRUMENT),
  );

  protected readonly sort = signal<Sort>({ key: 'month', descending: true });
  protected readonly rows = sorted(
    computed(() =>
      this.instruments().filter(
        (i) => this.assetClass() === 'All' || i.assetClass === this.assetClass(),
      ),
    ),
    this.sort,
    (row, key) => {
      const month = this.workspace.monthIndex();
      switch (key) {
        case 'price':
          return row.prices[month];
        case 'month':
          return row.monthReturns[month];
        case 'year':
          return row.yearReturns[month];
        default:
          return row.name;
      }
    },
  );

  /** The last years up to today, or further back when the chosen month lies before them. */
  protected readonly chart = computed(() => {
    const instrument = this.selected();
    const months = this.workspace.months().map((m) => m.id);
    if (!instrument || !months.length) {
      return undefined;
    }
    const count = this.years() * 12;
    const first = Math.max(0, Math.min(months.length - count, this.workspace.monthIndex()));
    return {
      months: months.slice(first, first + count),
      values: [instrument.startPrice, ...instrument.prices].slice(first, first + count + 1),
      returns: instrument.monthReturns.slice(first, first + count),
    };
  });

  protected readonly hovered = signal<{ instrument: InstrumentHistory; month: number } | undefined>(
    undefined,
  );
  protected readonly readout = computed(() => {
    const cell = this.hovered();
    return (
      cell &&
      `${cell.instrument.name}, ${monthName(this.workspace.months()[cell.month].id)}: ` +
        signedPercent(cell.instrument.monthReturns[cell.month])
    );
  });

  protected readonly direction = direction;
  protected readonly monthName = monthName;
  protected readonly price = price;
  protected readonly signedPercent = signedPercent;

  protected select(instrument: string): void {
    void this.router.navigate([], {
      queryParams: { instrument },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected hover(instrument: InstrumentHistory, month: number | undefined): void {
    this.hovered.set(month === undefined ? undefined : { instrument, month });
  }
}
