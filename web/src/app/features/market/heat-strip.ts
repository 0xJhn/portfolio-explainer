import { Component, computed, input, output } from '@angular/core';
import { signedPercent } from '../../core/format/format';

/** A month at or beyond this change has the full colour. */
export const HOTTEST = 25;

/** One cell per month. Losses run hot, gains run cold, and quiet months fade into the page. */
@Component({
  selector: 'app-heat-strip',
  template: `
    <svg
      role="img"
      preserveAspectRatio="none"
      [attr.viewBox]="'0 0 ' + returns().length + ' 1'"
      [attr.aria-label]="label()"
      (click)="pick($event)"
      (pointermove)="hovered.emit(monthAt($event))"
      (pointerleave)="hovered.emit(undefined)"
    >
      @for (cell of cells(); track $index) {
        <rect
          [attr.x]="$index + 0.05"
          width="0.9"
          height="1"
          [class]="cell.direction"
          [style.fill-opacity]="cell.strength"
        />
      }
    </svg>
    @if (selected() >= 0) {
      <span
        [style.left.%]="(selected() / returns().length) * 100"
        [style.width.%]="100 / returns().length"
      ></span>
    }
  `,
  styles: `
    :host {
      position: relative;
      display: block;
      height: 1.75rem;
      background: var(--raised);
    }

    svg {
      display: block;
      width: 100%;
      height: 100%;
      cursor: pointer;
    }

    .gain {
      fill: var(--gain-fill);
    }

    .loss {
      fill: var(--loss-fill);
    }

    span {
      position: absolute;
      top: -2px;
      bottom: -2px;
      outline: 2px solid var(--mark);
      pointer-events: none;
    }
  `,
})
export class HeatStrip {
  readonly returns = input.required<number[]>();
  readonly selected = input.required<number>();

  readonly picked = output<number>();
  readonly hovered = output<number | undefined>();

  protected readonly cells = computed(() =>
    this.returns().map((value) => ({
      direction: value < 0 ? 'loss' : 'gain',
      strength: Math.min(1, Math.abs(value) / HOTTEST).toFixed(2),
    })),
  );

  protected readonly label = computed(
    () =>
      `Monthly changes, from ${signedPercent(Math.min(...this.returns()))} ` +
      `to ${signedPercent(Math.max(...this.returns()))}`,
  );

  protected pick(event: MouseEvent): void {
    this.picked.emit(this.monthAt(event));
  }

  protected monthAt(event: MouseEvent): number {
    const { left, width } = (event.currentTarget as Element).getBoundingClientRect();
    const count = this.returns().length;
    return Math.min(count - 1, Math.max(0, Math.floor(((event.clientX - left) / width) * count)));
  }
}
