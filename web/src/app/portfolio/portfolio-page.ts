import { Component, computed, inject, linkedSignal } from '@angular/core';
import { ContributionChart } from './contribution-chart';
import { money, monthName, signedMoney, signedNumber } from './format';
import { PortfolioApi, ReportSelection } from './portfolio-api';

@Component({
  imports: [ContributionChart],
  selector: 'app-portfolio-page',
  templateUrl: './portfolio-page.html',
  styleUrl: './portfolio-page.css',
})
export class PortfolioPage {
  private readonly api = inject(PortfolioApi);

  protected readonly clients = this.api.clients();
  protected readonly months = this.api.months();
  protected readonly prices = this.api.prices();

  // Unknown until the API has answered, and then the page claims nothing about the prices.
  protected readonly priceOrigin = computed(() =>
    this.prices.hasValue() ? this.prices.value().origin : undefined,
  );

  // Start on the first client and the latest month, until the user picks something else.
  protected readonly clientId = linkedSignal(() =>
    this.clients.hasValue() ? this.clients.value()[0]?.id : undefined,
  );
  protected readonly month = linkedSignal(() =>
    this.months.hasValue() ? this.months.value().at(-1) : undefined,
  );

  private readonly selection = computed<ReportSelection | undefined>(() => {
    const clientId = this.clientId();
    const month = this.month();
    return clientId && month ? { clientId, month } : undefined;
  });

  protected readonly report = this.api.attribution(this.selection);
  protected readonly explanation = this.api.explanation(this.selection);

  protected readonly failed = computed(
    () => !!(this.clients.error() ?? this.months.error() ?? this.report.error()),
  );

  protected readonly money = money;
  protected readonly signedMoney = signedMoney;
  protected readonly signedNumber = signedNumber;
  protected readonly monthName = monthName;

  protected selected(event: Event): string {
    return (event.target as HTMLSelectElement).value;
  }

  protected retry(): void {
    for (const resource of [
      this.clients,
      this.months,
      this.prices,
      this.report,
      this.explanation,
    ]) {
      resource.reload();
    }
  }
}
