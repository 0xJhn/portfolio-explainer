import { Component, computed, input, output, signal } from '@angular/core';
import { compactMoney, direction, monthName, signedPercent } from '../core/format/format';

const LINE = { top: 4, bottom: 60 };
const BARS = { top: 68, bottom: 100 };

/**
 * A value over time with the return of every month below it, on one shared time axis.
 * It is also how you travel: click a month, or use the arrow keys.
 */
@Component({
  selector: 'app-month-chart',
  templateUrl: './month-chart.html',
  styleUrl: './month-chart.css',
})
export class MonthChart {
  /** Month ids such as "2026-11", oldest first. */
  readonly months = input.required<string[]>();
  /** One more than there are months, because the first month has a start too. */
  readonly values = input.required<number[]>();
  readonly returns = input.required<number[]>();
  readonly selected = input.required<string | undefined>();
  readonly label = input.required<string>();
  readonly format = input<(value: number) => string>(compactMoney);

  readonly picked = output<string>();

  private readonly hovered = signal<number | undefined>(undefined);

  protected readonly selectedIndex = computed(() => this.months().indexOf(this.selected() ?? ''));
  protected readonly focusIndex = computed(() => this.hovered() ?? this.selectedIndex());

  private readonly range = computed(() => {
    const min = Math.min(...this.values());
    const max = Math.max(...this.values());
    return { min, max, span: max - min || 1 };
  });

  protected readonly line = computed(() =>
    this.values()
      .map((value, i) => `${i},${this.y(value).toFixed(2)}`)
      .join(' '),
  );
  protected readonly area = computed(
    () => `0,${LINE.bottom} ${this.line()} ${this.months().length},${LINE.bottom}`,
  );

  protected readonly bars = computed(() => {
    const largest = Math.max(...this.returns().map(Math.abs)) || 1;
    const zero = (BARS.top + BARS.bottom) / 2;
    return this.returns().map((value) => {
      const height = (Math.abs(value) / largest) * (zero - BARS.top);
      return { y: value > 0 ? zero - height : zero, height, direction: direction(value) };
    });
  });

  /** A label at the first month of every year, for as far as there is room. */
  protected readonly years = computed(() =>
    this.months()
      .map((id, i) => ({ id, year: id.slice(0, 4), left: this.percent(i) }))
      .filter((m) => m.id.endsWith('-01')),
  );

  protected readonly axis = computed(() => ({
    max: this.format()(this.range().max),
    min: this.format()(this.range().min),
  }));

  protected readonly point = computed(() => {
    const i = this.focusIndex();
    return i < 0
      ? undefined
      : {
          left: this.percent(i + 1),
          top: this.y(this.values()[i + 1]),
          columnLeft: this.percent(i),
          width: this.percent(1),
          month: monthName(this.months()[i]),
          value: this.format()(this.values()[i + 1]),
          change: signedPercent(this.returns()[i]),
          direction: direction(this.returns()[i]),
        };
  });

  protected readonly valueText = computed(() => {
    const i = this.selectedIndex();
    return i < 0
      ? ''
      : `${monthName(this.months()[i])}, ${signedPercent(this.returns()[i])}, ${this.format()(this.values()[i + 1])}`;
  });

  protected hover(event: PointerEvent): void {
    this.hovered.set(this.monthAt(event));
  }

  protected leave(): void {
    this.hovered.set(undefined);
  }

  protected pick(event: MouseEvent): void {
    this.picked.emit(this.months()[this.monthAt(event)]);
  }

  protected onKey(event: KeyboardEvent): void {
    const last = this.months().length - 1;
    const current = this.selectedIndex();
    const target: Record<string, number> = {
      ArrowLeft: current - 1,
      ArrowDown: current - 1,
      ArrowRight: current + 1,
      ArrowUp: current + 1,
      PageDown: current - 12,
      PageUp: current + 12,
      Home: 0,
      End: last,
    };
    if (event.key in target) {
      event.preventDefault();
      this.picked.emit(this.months()[Math.min(last, Math.max(0, target[event.key]))]);
    }
  }

  private monthAt(event: MouseEvent): number {
    const { left, width } = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const month = Math.floor(((event.clientX - left) / width) * this.months().length);
    return Math.min(this.months().length - 1, Math.max(0, month));
  }

  private y(value: number): number {
    const { min, span } = this.range();
    return LINE.bottom - ((value - min) / span) * (LINE.bottom - LINE.top);
  }

  private percent(months: number): number {
    return (months / this.months().length) * 100;
  }
}
