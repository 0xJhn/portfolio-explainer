import { Component, computed, inject } from '@angular/core';
import { Workspace } from '../core/workspace/workspace';

/** Says which figures are real. It claims nothing about the prices until the API has answered. */
@Component({
  selector: 'app-data-notice',
  template: `
    <p>
      @switch (origin()) {
        @case ('Real') {
          Fictional clients. Crypto prices (<a href="https://www.bitstamp.net">Bitstamp</a>) and
          exchange rates (<a href="https://frankfurter.dev">European Central Bank</a>) are real
          month-end closes. Stock and bond prices are invented.
        }
        @case ('SampleAfterFailure') {
          Fictional clients. The real crypto prices could not be loaded, so all prices are invented.
        }
        @case ('Sample') {
          Fictional clients and invented prices.
        }
        @default {
          Fictional clients.
        }
      }
      Not investment advice.
    </p>
  `,
  styles: `
    p {
      padding: var(--space-3) var(--space-5);
      border-top: 1px solid var(--line);
      color: var(--ink-soft);
      font-size: var(--text-sm);
    }
  `,
})
export class DataNotice {
  private readonly prices = inject(Workspace).prices;

  protected readonly origin = computed(() =>
    this.prices.hasValue() ? this.prices.value().origin : undefined,
  );
}
