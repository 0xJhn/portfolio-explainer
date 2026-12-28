import { Component, computed, input } from '@angular/core';
import { signedMoney, signedNumber } from './format';
import { HoldingContribution } from './portfolio.models';

/** Bars grow left (loss) or right (gain) from a shared zero line. */
@Component({
  selector: 'app-contribution-chart',
  templateUrl: './contribution-chart.html',
  styleUrl: './contribution-chart.css',
})
export class ContributionChart {
  readonly contributions = input.required<HoldingContribution[]>();
  readonly currency = input.required<string>();

  protected readonly scale = computed(() => {
    const points = this.contributions().map((c) => c.contributionPoints);
    const min = Math.min(0, ...points);
    const range = Math.max(0, ...points) - min || 1;
    return { zero: (-min / range) * 100, perPoint: 100 / range };
  });

  protected readonly bars = computed(() => {
    const { zero, perPoint } = this.scale();
    return this.contributions().map((c) => {
      const width = Math.abs(c.contributionPoints) * perPoint;
      const loss = c.contributionPoints < 0;
      return {
        id: c.instrumentId,
        name: c.name,
        loss,
        width,
        start: loss ? zero - width : zero,
        end: loss ? zero - width : zero + width,
        label: signedNumber(c.contributionPoints),
        ownReturn: `${signedNumber(c.returnPercent)}%`,
        price: signedMoney(c.priceEffect, this.currency()),
        exchange: signedMoney(c.currencyEffect, this.currency()),
      };
    });
  });
}
