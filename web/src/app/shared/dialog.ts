import { Component, ElementRef, afterNextRender, input, output, viewChild } from '@angular/core';
import { Icon } from './icon';

/**
 * A native dialog, so the browser keeps the focus inside and closes it with Escape.
 * It is open as long as it is on the page.
 */
@Component({
  imports: [Icon],
  selector: 'app-dialog',
  template: `
    <dialog
      #dialog
      [class]="kind()"
      [attr.aria-label]="heading()"
      (cancel)="$event.preventDefault(); closed.emit()"
      (mousedown)="closeOutside($event)"
    >
      @if (kind() !== 'palette') {
        <header>
          <h2>{{ heading() }}</h2>
          <button type="button" class="quiet icon" aria-label="Close" (click)="closed.emit()">
            <app-icon name="close" />
          </button>
        </header>
      }
      <ng-content />
    </dialog>
  `,
  styleUrl: './dialog.css',
})
export class Dialog {
  readonly heading = input.required<string>();
  readonly kind = input<'drawer' | 'confirm' | 'palette'>('drawer');
  readonly closed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => this.dialog().nativeElement.showModal());
  }

  /** The backdrop belongs to the dialog element, while everything inside is a child of it. */
  protected closeOutside(event: MouseEvent): void {
    const { left, right, top, bottom } = this.dialog().nativeElement.getBoundingClientRect();
    const inside =
      event.clientX >= left &&
      event.clientX <= right &&
      event.clientY >= top &&
      event.clientY <= bottom;
    if (event.target === this.dialog().nativeElement && !inside) {
      this.closed.emit();
    }
  }
}
