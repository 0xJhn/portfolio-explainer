import { Component, Signal, computed, input, model } from '@angular/core';
import { Icon } from './icon';

export interface Sort {
  key: string;
  descending: boolean;
}

/** Sorts rows by the figure or text that belongs to the chosen column. Empty values go last. */
export function sorted<T>(
  rows: Signal<T[]>,
  sort: Signal<Sort>,
  value: (row: T, key: string) => string | number | null,
): Signal<T[]> {
  return computed(() => {
    const { key, descending } = sort();
    return [...rows()].sort((a, b) => {
      const [x, y] = [value(a, key), value(b, key)];
      if (x === null || y === null) {
        return x === y ? 0 : x === null ? 1 : -1;
      }
      const order = typeof x === 'string' ? x.localeCompare(String(y), 'en') : x - Number(y);
      return descending ? -order : order;
    });
  });
}

/** Use it as an attribute on a table header: `<th appSortBy="value" [(sort)]="sort">Value</th>`. */
@Component({
  imports: [Icon],
  selector: 'th[appSortBy]',
  template: `
    <button type="button" (click)="change()">
      <ng-content />
      @if (active()) {
        <app-icon [name]="sort().descending ? 'descending' : 'ascending'" />
      }
    </button>
  `,
  host: {
    scope: 'col',
    '[attr.aria-sort]': "active() ? (sort().descending ? 'descending' : 'ascending') : null",
  },
  styles: `
    app-icon {
      --icon-size: 0.875rem;
    }
  `,
})
export class SortHeader {
  readonly appSortBy = input.required<string>();
  readonly sort = model.required<Sort>();
  /** Text reads best from A to Z, figures from high to low. */
  readonly text = input(false);

  protected readonly active = computed(() => this.sort().key === this.appSortBy());

  protected change(): void {
    this.sort.set({
      key: this.appSortBy(),
      descending: this.active() ? !this.sort().descending : !this.text(),
    });
  }
}
