import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ClientEditor } from './client-editor';
import { ContributionChart } from './contribution-chart';
import { longDate, money, monthName, signedMoney, signedNumber } from './format';
import { PortfolioApi, ReportSelection } from './portfolio-api';
import { ClientSummary, Month } from './portfolio.models';

@Component({
  imports: [ClientEditor, ContributionChart],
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

  // Start on the first client and the latest month. Keep the user's choice when the list reloads.
  protected readonly clientId = linkedSignal<ClientSummary[], string | undefined>({
    source: () => (this.clients.hasValue() ? this.clients.value() : []),
    computation: (clients, previous) =>
      clients.some((c) => c.id === previous?.value) ? previous?.value : clients[0]?.id,
  });
  protected readonly month = linkedSignal(() =>
    this.months.hasValue() ? this.months.value().at(-1)?.id : undefined,
  );

  protected readonly clientName = computed(() =>
    this.clients.hasValue()
      ? this.clients.value().find((c) => c.id === this.clientId())?.name
      : undefined,
  );
  protected readonly selectedMonth = computed(() =>
    this.months.hasValue() ? this.months.value().find((m) => m.id === this.month()) : undefined,
  );

  /** Newest first, so recent months are at the top of a long list. */
  protected readonly years = computed(() => {
    const years = new Map<string, Month[]>();
    for (const month of this.months.hasValue() ? [...this.months.value()].reverse() : []) {
      const year = month.id.slice(0, 4);
      years.set(year, [...(years.get(year) ?? []), month]);
    }
    return [...years].map(([year, months]) => ({ year, months }));
  });

  protected readonly mode = signal<'view' | 'add' | 'edit' | 'delete'>('view');
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);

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

  protected readonly longDate = longDate;
  protected readonly money = money;
  protected readonly signedMoney = signedMoney;
  protected readonly signedNumber = signedNumber;
  protected readonly monthName = monthName;

  protected selected(event: Event): string {
    return (event.target as HTMLSelectElement).value;
  }

  protected show(mode: 'view' | 'add' | 'edit' | 'delete'): void {
    this.deleteFailed.set(false);
    this.mode.set(mode);
  }

  protected onSaved(id: string): void {
    this.show('view');
    if (id === this.clientId()) {
      this.report.reload();
      this.explanation.reload();
    }
    this.clientId.set(id);
    this.clients.reload();
  }

  protected async delete(id: string): Promise<void> {
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.api.delete(id));
      this.clients.update((clients) => clients?.filter((c) => c.id !== id));
      this.show('view');
    } catch {
      this.deleteFailed.set(true);
    } finally {
      this.deleting.set(false);
    }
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
