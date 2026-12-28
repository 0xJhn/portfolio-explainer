import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import { ClientsApi } from '../api/clients-api';
import { MarketApi } from '../api/market-api';

/** What every screen shares: the lists, and the month that you are looking at. */
@Injectable({ providedIn: 'root' })
export class Workspace {
  private readonly router = inject(Router);

  readonly clients = inject(ClientsApi).all();
  readonly market = inject(MarketApi).history();
  readonly prices = inject(MarketApi).prices();

  /** The address keeps the month, so a screen can be shared, bookmarked and reloaded. */
  private readonly requestedMonth = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => this.router.parseUrl(event.urlAfterRedirects).queryParamMap.get('month')),
    ),
  );

  readonly months = computed(() => (this.market.hasValue() ? this.market.value().months : []));

  /** Unknown until the list and the address are. An unknown month in the address gives the latest. */
  readonly month = computed(() =>
    this.requestedMonth() === undefined
      ? undefined
      : (this.months().find((m) => m.id === this.requestedMonth()) ?? this.months().at(-1)),
  );
  readonly monthId = computed(() => this.month()?.id);
  readonly monthIndex = computed(() => this.months().findIndex((m) => m.id === this.monthId()));

  readonly failed = computed(() => !!(this.market.error() ?? this.clients.error()));

  /** Read out and shown for a moment, such as "Saved Anna Bos". */
  readonly notice = signal('');
  private noticeTimer?: ReturnType<typeof setTimeout>;

  selectMonth(id: string): void {
    void this.router.navigate([], {
      queryParams: { month: id },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  /** Moves a number of months, and stops at either end. */
  step(months: number): void {
    const month = this.months()[this.monthIndex() + months];
    if (month) {
      this.selectMonth(month.id);
    }
  }

  announce(text: string): void {
    clearTimeout(this.noticeTimer);
    this.notice.set(text);
    this.noticeTimer = setTimeout(() => this.notice.set(''), 4000);
  }

  reload(): void {
    this.clients.reload();
    this.market.reload();
    this.prices.reload();
  }
}
