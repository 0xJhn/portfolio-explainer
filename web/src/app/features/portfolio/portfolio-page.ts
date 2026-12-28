import { Component, computed, effect, inject, input, linkedSignal, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { ReportsApi } from '../../core/api/reports-api';
import {
  direction,
  longDate,
  money,
  monthName,
  signedMoney,
  signedNumber,
  signedPercent,
} from '../../core/format/format';
import { AttributionReport } from '../../core/models/report.models';
import { Workspace } from '../../core/workspace/workspace';
import { Icon } from '../../shared/icon';
import { MonthChart } from '../../shared/month-chart';
import { MonthPicker } from '../../shared/month-picker';
import { ClientDialogState } from '../clients/client-dialog-state';
import { BridgeChart } from './bridge-chart';
import { ExplanationPanel } from './explanation-panel';
import { HoldingsTable } from './holdings-table';

/** Why one client's portfolio moved in one month. */
@Component({
  imports: [BridgeChart, ExplanationPanel, HoldingsTable, Icon, MonthChart, MonthPicker],
  selector: 'app-portfolio-page',
  templateUrl: './portfolio-page.html',
  styleUrl: './portfolio-page.css',
})
export class PortfolioPage {
  private readonly router = inject(Router);
  private readonly api = inject(ReportsApi);
  protected readonly workspace = inject(Workspace);
  protected readonly dialogs = inject(ClientDialogState);

  /** From the address. Without one, the first client is shown. */
  readonly clientId = input<string>();

  protected readonly clients = computed(() =>
    this.workspace.clients.hasValue() ? this.workspace.clients.value() : [],
  );
  protected readonly selectedId = computed(() => this.clientId() ?? this.clients()[0]?.id);
  protected readonly client = computed(() =>
    this.clients().find((c) => c.id === this.selectedId()),
  );

  protected readonly report = this.api.attribution(this.selectedId, this.workspace.monthId);
  protected readonly explanation = this.api.explanation(this.selectedId, this.workspace.monthId);
  protected readonly history = this.api.history(this.selectedId);

  /** Keeps the last report on the page while the next one loads, so the bars move instead of blink. */
  protected readonly shown = linkedSignal<
    AttributionReport | undefined,
    AttributionReport | undefined
  >({
    source: () => (this.report.hasValue() ? this.report.value() : undefined),
    computation: (report, previous) => report ?? previous?.value,
  });
  protected readonly loading = computed(() => this.report.isLoading());

  /** The instrument that is pointed at in the chart, the text or the table. All three light it up. */
  protected readonly highlighted = signal<string | null>(null);

  protected readonly headline = computed(() => {
    const report = this.shown();
    if (!report) {
      return '';
    }
    const mover = [...report.contributions].sort(
      (a, b) => Math.abs(b.contributionPoints) - Math.abs(a.contributionPoints),
    )[0];
    if (!mover || !direction(mover.contributionPoints)) {
      return 'No holding moved it noticeably.';
    }
    return `${mover.name} moved it most, by ${signedNumber(mover.contributionPoints)} points.`;
  });

  protected readonly timeline = computed(() => {
    const history = this.history.hasValue() ? this.history.value() : [];
    return history.length
      ? {
          months: history.map((m) => m.month),
          values: [history[0].startValue, ...history.map((m) => m.endValue)],
          returns: history.map((m) => m.returnPercent),
        }
      : undefined;
  });

  protected readonly direction = direction;
  protected readonly longDate = longDate;
  protected readonly money = money;
  protected readonly monthName = monthName;
  protected readonly signedMoney = signedMoney;
  protected readonly signedPercent = signedPercent;

  constructor() {
    const title = inject(Title);
    effect(() => {
      const name = this.client()?.name;
      if (name) {
        title.setTitle(`${name} | Portfolio Explainer`);
      }
    });
  }

  protected selectClient(event: Event): void {
    void this.router.navigate(['/portfolio', (event.target as HTMLSelectElement).value], {
      queryParamsHandling: 'merge',
    });
  }

  protected retry(): void {
    this.report.reload();
    this.explanation.reload();
    this.history.reload();
  }
}
