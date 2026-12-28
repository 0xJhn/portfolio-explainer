import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { direction, monthName, price, signedPercent } from '../core/format/format';
import { Workspace } from '../core/workspace/workspace';

/** Where the coins ended the chosen month. It stands still, because these are closing prices and not live ones. */
@Component({
  imports: [RouterLink],
  selector: 'app-ticker',
  template: `
    @if (workspace.month(); as month) {
      <span class="period">Close {{ monthName(month.id, 'short') }}</span>
      <ul>
        @for (coin of coins(); track coin.id) {
          <li>
            <a routerLink="/market" [queryParams]="{ instrument: coin.id }">
              <span class="ticker">{{ coin.id }}</span>
              {{ coin.price }}
              <span [class]="coin.direction">{{ coin.change }}</span>
            </a>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      overflow: hidden;
      height: 100%;
      border-left: 1px solid var(--frame-line);
      color: var(--frame-ink-soft);
      font-size: var(--text-sm);
      white-space: nowrap;
    }

    .period {
      padding: 0 var(--space-4);
    }

    ul {
      display: flex;
      flex-wrap: wrap;
      overflow: hidden;
      height: 100%;
    }

    a {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      height: 3.5rem;
      padding: 0 var(--space-4);
      color: inherit;
      text-decoration: none;
    }

    a:hover {
      background: rgb(255 255 255 / 5%);
    }

    a:focus-visible {
      outline-color: var(--frame-primary);
      outline-offset: -3px;
    }

    .ticker {
      color: var(--frame-ink);
    }

    .gain {
      color: var(--frame-gain);
    }

    .loss {
      color: var(--frame-loss);
    }
  `,
})
export class Ticker {
  protected readonly workspace = inject(Workspace);
  protected readonly monthName = monthName;

  protected readonly coins = computed(() => {
    const month = this.workspace.monthIndex();
    const instruments = this.workspace.market.hasValue()
      ? this.workspace.market.value().instruments
      : [];
    return instruments
      .filter((i) => i.assetClass === 'Crypto')
      .map((i) => ({
        id: i.id,
        price: price(i.prices[month]),
        change: signedPercent(i.monthReturns[month]),
        direction: direction(i.monthReturns[month]),
      }));
  });
}
