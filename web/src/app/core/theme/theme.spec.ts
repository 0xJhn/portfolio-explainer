import { TestBed } from '@angular/core/testing';
import { Theme } from './theme';

describe('Theme', () => {
  const root = document.documentElement;

  afterEach(() => {
    localStorage.clear();
    delete root.dataset['theme'];
  });

  it('starts with the theme that the page was painted in', () => {
    root.dataset['theme'] = 'light';
    expect(TestBed.inject(Theme).current()).toBe('light');
  });

  it('switches the page and remembers it for the next visit', () => {
    const theme = TestBed.inject(Theme);
    theme.toggle();
    expect(root.dataset['theme']).toBe('light');
    expect(localStorage.getItem('theme')).toBe('light');

    theme.toggle();
    expect(root.dataset['theme']).toBe('dark');
    expect(localStorage.getItem('theme')).toBe('dark');
  });

  it('counts a second click before the first fade has started', () => {
    const waiting: (() => void)[] = [];
    const page = document as { startViewTransition?: unknown };
    page.startViewTransition = (apply: () => void) => {
      waiting.push(apply);
      return { ready: Promise.reject(new Error('skipped')) };
    };
    try {
      const theme = TestBed.inject(Theme);
      theme.toggle();
      theme.toggle();
      waiting.forEach((apply) => apply());
    } finally {
      delete page.startViewTransition;
    }

    expect(root.dataset['theme']).toBe('dark');
  });
});
