import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReportsApi } from '../../core/api/reports-api';
import {
  direction,
  money,
  monthName,
  signedMoney,
  signedNumber,
  signedPercent,
} from '../../core/format/format';
import { BookOverview, ClientResult } from '../../core/models/report.models';
import { Workspace } from '../../core/workspace/workspace';
import { AllocationBar } from '../../shared/allocation-bar';
import { Icon } from '../../shared/icon';
import { MonthPicker } from '../../shared/month-picker';
import { Sort, SortHeader, sorted } from '../../shared/sorting';
import { Sparkline } from '../../shared/sparkline';
import { ClientDialogState } from './client-dialog-state';

/** All clients in one month: who needs a call, and why. */
@Component({
  imports: [AllocationBar, Icon, MonthPicker, RouterLink, SortHeader, Sparkline],
  selector: 'app-clients-page',
  templateUrl: './clients-page.html',
  styleUrl: './clients-page.css',
})
export class ClientsPage {
  protected readonly workspace = inject(Workspace);
  protected readonly dialogs = inject(ClientDialogState);
  protected readonly overview = inject(ReportsApi).overview(this.workspace.monthId);

  /** Keeps the last month on the page while the next one loads. */
  protected readonly shown = linkedSignal<BookOverview | undefined, BookOverview | undefined>({
    source: () => (this.overview.hasValue() ? this.overview.value() : undefined),
    computation: (overview, previous) => overview ?? previous?.value,
  });

  protected readonly query = signal('');
  private readonly matching = computed(() => {
    const query = this.query().trim().toLowerCase();
    return (this.shown()?.clients ?? []).filter((c) => c.name.toLowerCase().includes(query));
  });

  /** The biggest losses first, because those clients call first. */
  protected readonly sort = signal<Sort>({ key: 'returnPercent', descending: false });
  protected readonly rows = sorted(this.matching, this.sort, (row, key) =>
    key === 'mover'
      ? (row.mover?.contributionPoints ?? null)
      : (row[key as 'name' | 'value' | 'change' | 'returnPercent'] ?? null),
  );

  private readonly largest = computed(
    () => Math.max(...(this.shown()?.clients ?? []).map((c) => Math.abs(c.returnPercent))) || 1,
  );

  protected readonly split = computed(() => {
    const clients = this.shown()?.clients ?? [];
    const fell = clients.filter((c) => direction(c.returnPercent) === 'loss').length;
    const rose = clients.filter((c) => direction(c.returnPercent) === 'gain').length;
    return `${rose} of ${clients.length} clients gained, ${fell} lost.`;
  });

  protected readonly direction = direction;
  protected readonly money = money;
  protected readonly monthName = monthName;
  protected readonly signedMoney = signedMoney;
  protected readonly signedNumber = signedNumber;
  protected readonly signedPercent = signedPercent;

  protected bar(row: ClientResult): { width: number; left: number } {
    const width = (Math.abs(row.returnPercent) / this.largest()) * 50;
    return { width, left: row.returnPercent < 0 ? 50 - width : 50 };
  }

  protected text(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }
}
