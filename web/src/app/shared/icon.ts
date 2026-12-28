import { Component, computed, input } from '@angular/core';

/** One family: a 20 by 20 grid, 1.5 lines and square ends. */
const PATHS = {
  portfolio: 'M2.5 3.5h3.5v13H2.5zM8 3.5h3.5v7H8zM14 7.5h3.5v9H14z',
  clients:
    'M7.5 9.5a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM2 16.5v-1.5l2-2.5h7l2 2.5v1.5M13 4a3 3 0 0 1 0 5.5M14.5 12.5l3.5 2.5v1.5',
  market: 'M3 3v14h14M6 12.5l3.5-4 3 2.5L17 5.5',
  search: 'M9 14.5a5.5 5.5 0 1 0 0-11 5.5 5.5 0 0 0 0 11zM13 13l4.5 4.5',
  sun: 'M10 13.5a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7zM10 1.5v2M10 16.5v2M1.5 10h2M16.5 10h2M4 4l1.4 1.4M14.6 14.6 16 16M4 16l1.4-1.4M14.6 5.4 16 4',
  moon: 'M16.5 12.5A7 7 0 0 1 7.5 3.5a7 7 0 1 0 9 9z',
  plus: 'M10 4v12M4 10h12',
  edit: 'M3.5 16.5v-3l9.5-9.5 3 3-9.5 9.5zM11 6l3 3',
  delete: 'M3.5 5.5h13M8 5.5v-2h4v2M5 5.5l.8 11h8.4l.8-11M8.5 8.5v5M11.5 8.5v5',
  previous: 'M12 4.5 6.5 10l5.5 5.5',
  next: 'M8 4.5 13.5 10 8 15.5',
  close: 'M4.5 4.5l11 11M15.5 4.5l-11 11',
  check: 'M4 10.5l4 4 8-9',
  warning: 'M10 3 18 16.5H2zM10 8v4M10 14v.5',
  dice: 'M3.5 3.5h13v13h-13zM6.8 6.8h.4v.4h-.4zM12.8 6.8h.4v.4h-.4zM9.8 9.8h.4v.4h-.4zM6.8 12.8h.4v.4h-.4zM12.8 12.8h.4v.4h-.4z',
  ascending: 'M10 16V4.5M5.5 9 10 4.5 14.5 9',
  descending: 'M10 4v11.5M5.5 11l4.5 4.5 4.5-4.5',
};

export type IconName = keyof typeof PATHS;

@Component({
  selector: 'app-icon',
  template: ` <svg viewBox="0 0 20 20" aria-hidden="true"><path [attr.d]="path()" /></svg> `,
  styles: `
    :host {
      display: inline-flex;
      flex: none;
    }

    svg {
      width: var(--icon-size, 1.125rem);
      height: var(--icon-size, 1.125rem);
      fill: none;
      stroke: currentColor;
      stroke-linejoin: miter;
      stroke-linecap: square;
      stroke-width: 1.5;
    }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();

  protected readonly path = computed(() => PATHS[this.name()]);
}
