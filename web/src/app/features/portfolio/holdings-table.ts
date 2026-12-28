import { Component, computed, input, linkedSignal, model } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  direction,
  longDate,
  money,
  percent,
  signedMoney,
  signedNumber,
  signedPercent,
} from '../../core/format/format';
import { AttributionReport, HoldingContribution } from '../../core/models/report.models';
import { Sort, SortHeader, sorted } from '../../shared/sorting';

@Component({
  imports: [RouterLink, SortHeader],
  selector: 'app-holdings-table',
  templateUrl: './holdings-table.html',
  styleUrl: './holdings-table.css',
})
export class HoldingsTable {
  readonly report = input.required<AttributionReport>();
  readonly highlighted = model<string | null>(null);

  /** Starts with what caused the result, unless the reader chose another column. */
  protected readonly sort = linkedSignal<boolean, Sort>({
    source: () => this.report().returnPercent > 0,
    computation: (gained, previous) =>
      previous && previous.value.key !== 'contributionPoints'
        ? previous.value
        : { key: 'contributionPoints', descending: gained },
  });
  protected readonly rows = sorted(
    computed(() => this.report().contributions),
    this.sort,
    (row, key) => row[key as keyof HoldingContribution],
  );

  /** The longest bar fills its half of the column. */
  private readonly largest = computed(
    () => Math.max(...this.rows().map((r) => Math.abs(r.contributionPoints))) || 1,
  );

  protected readonly direction = direction;
  protected readonly longDate = longDate;
  protected readonly money = money;
  protected readonly signedMoney = signedMoney;
  protected readonly signedNumber = signedNumber;
  protected readonly signedPercent = signedPercent;

  protected weight(row: HoldingContribution): string {
    return percent((row.startValue / this.report().startValue) * 100);
  }

  protected bar(row: HoldingContribution): { width: number; left: number } {
    const width = (Math.abs(row.contributionPoints) / this.largest()) * 50;
    return { width, left: row.contributionPoints < 0 ? 50 - width : 50 };
  }
}
