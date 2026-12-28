import { DOCUMENT } from '@angular/common';
import { Injectable, inject, signal } from '@angular/core';

export type ThemeName = 'dark' | 'light';

/** Also used by the script in index.html, which sets the theme before the first paint. */
const STORAGE_KEY = 'theme';

@Injectable({ providedIn: 'root' })
export class Theme {
  private readonly document = inject(DOCUMENT);

  readonly current = signal<ThemeName>(
    this.document.documentElement.dataset['theme'] === 'light' ? 'light' : 'dark',
  );

  toggle(): void {
    const next = this.current() === 'dark' ? 'light' : 'dark';
    const apply = () => {
      this.document.documentElement.dataset['theme'] = next;
    };
    // At once, because the browser may start the fade later and a second click has to count.
    this.current.set(next);

    // Fades the whole page at once instead of every element at its own speed.
    if (this.document.startViewTransition) {
      // A new click skips the fade that is still running, which is no error.
      this.document.startViewTransition(apply).ready.catch(() => undefined);
    } else {
      apply();
    }

    try {
      localStorage.setItem(STORAGE_KEY, next);
    } catch {
      // Storage can be blocked. The theme then lasts until the page is reloaded.
    }
  }
}
