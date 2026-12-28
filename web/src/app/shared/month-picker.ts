import { Component, computed, inject } from '@angular/core';
import { monthName } from '../core/format/format';
import { Month } from '../core/models/market.models';
import { Workspace } from '../core/workspace/workspace';
import { Icon } from './icon';

/** Steps through the months one by one, or jumps to any of them. */
@Component({
  imports: [Icon],
  selector: 'app-month-picker',
  template: `
    <button
      type="button"
      class="icon"
      aria-label="Previous month"
      [disabled]="workspace.monthIndex() <= 0"
      (click)="workspace.step(-1)"
    >
      <app-icon name="previous" />
    </button>
    <select aria-label="Month" (change)="select($event)">
      @for (group of years(); track group.year) {
        <optgroup [label]="group.year">
          @for (month of group.months; track month.id) {
            <option [value]="month.id" [selected]="month.id === workspace.monthId()">
              {{ monthName(month.id) }}
            </option>
          }
        </optgroup>
      }
    </select>
    <button
      type="button"
      class="icon"
      aria-label="Next month"
      [disabled]="workspace.monthIndex() >= workspace.months().length - 1"
      (click)="workspace.step(1)"
    >
      <app-icon name="next" />
    </button>
  `,
  styles: `
    :host {
      display: flex;
    }

    select {
      width: 11rem;
      margin: 0 -1px;
      border-radius: 0;
    }

    button:first-child {
      border-radius: var(--radius-control) 0 0 var(--radius-control);
    }

    button:last-child {
      border-radius: 0 var(--radius-control) var(--radius-control) 0;
    }

    :is(button, select):is(:hover, :focus-visible) {
      position: relative;
      z-index: 1;
    }

    @media (max-width: 40rem) {
      :host,
      select {
        flex: 1;
      }
    }
  `,
})
export class MonthPicker {
  protected readonly workspace = inject(Workspace);
  protected readonly monthName = monthName;

  /** Newest first, so recent months are at the top of a long list. */
  protected readonly years = computed(() => {
    const years = new Map<string, Month[]>();
    for (const month of [...this.workspace.months()].reverse()) {
      const year = month.id.slice(0, 4);
      years.set(year, [...(years.get(year) ?? []), month]);
    }
    return [...years].map(([year, months]) => ({ year, months }));
  });

  protected select(event: Event): void {
    this.workspace.selectMonth((event.target as HTMLSelectElement).value);
  }
}
