import { Component, computed, input } from '@angular/core';

const WIDTH = 88;
const HEIGHT = 24;
const EDGE = 3;

/** The shape of a trend without axes. The figures are always next to it. */
@Component({
  selector: 'app-sparkline',
  template: `
    <svg viewBox="0 0 ${WIDTH} ${HEIGHT}" aria-hidden="true" [class]="trend()">
      <polyline [attr.points]="line().points" />
      <circle [attr.cx]="line().x" [attr.cy]="line().y" r="2" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-block;
      vertical-align: middle;
    }

    svg {
      display: block;
      width: 5.5rem;
      height: 1.5rem;
      color: var(--ink-faint);
    }

    .gain {
      color: var(--gain-fill);
    }

    .loss {
      color: var(--loss-fill);
    }

    polyline {
      fill: none;
      stroke: currentColor;
      stroke-linejoin: round;
      stroke-width: 1.5;
    }

    circle {
      fill: currentColor;
    }
  `,
})
export class Sparkline {
  readonly values = input.required<number[]>();

  protected readonly trend = computed(() => {
    const change = (this.values().at(-1) ?? 0) - this.values()[0];
    return change > 0 ? 'gain' : change < 0 ? 'loss' : '';
  });

  protected readonly line = computed(() => {
    const values = this.values();
    const min = Math.min(...values);
    const range = Math.max(...values) - min;
    const step = (WIDTH - EDGE * 2) / Math.max(1, values.length - 1);
    const points = values.map((value, i) => ({
      x: EDGE + i * step,
      y: range ? HEIGHT - EDGE - ((value - min) / range) * (HEIGHT - EDGE * 2) : HEIGHT / 2,
    }));
    const last = points.at(-1) ?? { x: 0, y: 0 };
    return { points: points.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' '), ...last };
  });
}
