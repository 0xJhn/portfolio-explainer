import { Component, computed, input } from '@angular/core';
import { percent } from '../core/format/format';
import { AssetShare } from '../core/models/report.models';

/** How a portfolio is split over types of investment. */
@Component({
  selector: 'app-allocation-bar',
  template: `
    <div class="bar" role="img" [attr.aria-label]="label()">
      @for (share of shown(); track share.assetClass) {
        <span
          [class]="share.assetClass"
          [style.flex-grow]="share.percent"
          [title]="text(share)"
        ></span>
      }
    </div>
    @if (legend()) {
      <ul aria-hidden="true">
        @for (share of shown(); track share.assetClass) {
          <li><i [class]="share.assetClass"></i>{{ text(share) }}</li>
        }
      </ul>
    }
  `,
  styles: `
    :host {
      display: block;
      min-width: 6rem;
    }

    .bar {
      display: flex;
      gap: 2px;
      height: 0.5rem;
    }

    .bar span {
      min-width: 2px;
      transition: flex-grow var(--settle);
    }

    ul {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-1) var(--space-4);
      margin-top: var(--space-2);
      color: var(--ink-soft);
      font-size: var(--text-sm);
    }

    li {
      display: flex;
      align-items: center;
      gap: var(--space-2);
    }

    i {
      width: 0.625rem;
      height: 0.625rem;
    }

    .Stock {
      background: var(--class-stock);
    }

    .Bond {
      background: var(--class-bond);
    }

    .Crypto {
      background: var(--class-crypto);
    }

    .Cash {
      background: var(--class-cash);
    }
  `,
})
export class AllocationBar {
  readonly shares = input.required<AssetShare[]>();
  readonly legend = input(false);

  protected readonly shown = computed(() => this.shares().filter((s) => s.percent > 0));
  protected readonly label = computed(() => this.shown().map(this.text).join(', '));

  protected text(share: AssetShare): string {
    return `${share.assetClass} ${percent(share.percent)}`;
  }
}
