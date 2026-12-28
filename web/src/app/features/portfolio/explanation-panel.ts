import { Component, computed, input, model } from '@angular/core';
import { Explanation, HoldingContribution } from '../../core/models/report.models';
import { Icon } from '../../shared/icon';

/** The report in words, with who wrote them and what was checked. */
@Component({
  imports: [Icon],
  selector: 'app-explanation-panel',
  templateUrl: './explanation-panel.html',
  styleUrl: './explanation-panel.css',
})
export class ExplanationPanel {
  /** Leave out while it is being written. */
  readonly explanation = input.required<Explanation | undefined>();
  readonly failed = input.required<boolean>();
  readonly holdings = input.required<HoldingContribution[]>();
  readonly highlighted = model<string | null>(null);

  /** Cuts the text around the names of holdings, so that each can point at its own bar. */
  protected readonly parts = computed(() => {
    const text = this.explanation()?.text ?? '';
    const ids = new Map(this.holdings().map((h) => [h.name.toLowerCase(), h.instrumentId]));
    // Longest first, so a name is not mistaken for a shorter one inside it.
    const names = [...ids.keys()]
      .sort((a, b) => b.length - a.length)
      .map((name) => name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
    return (names.length ? text.split(new RegExp(`\\b(${names.join('|')})\\b`, 'i')) : [text]).map(
      (part) => ({ text: part, id: ids.get(part.toLowerCase()) }),
    );
  });
}
