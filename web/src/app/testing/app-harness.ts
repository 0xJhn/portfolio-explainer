import { provideLocationMocks } from '@angular/common/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { App } from '../app';
import { appConfig } from '../app.config';
import { clients, explanation, history, market, report } from './test-data';

/** The whole app with its real routes. Only the API is played by the test. */
export class AppHarness {
  private constructor(
    readonly page: HTMLElement,
    readonly http: HttpTestingController,
    private readonly router: Router,
  ) {}

  /** Opens an address. The API has not answered anything yet. */
  static async open(url: string): Promise<AppHarness> {
    // The test DOM knows the dialog element but cannot open it.
    HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
      this.open = true;
    };
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...appConfig.providers, provideHttpClientTesting(), provideLocationMocks()],
    });
    const { nativeElement } = TestBed.createComponent(App);
    const app = new AppHarness(
      nativeElement,
      TestBed.inject(HttpTestingController),
      TestBed.inject(Router),
    );
    await app.router.navigateByUrl(url);
    await app.settle();
    return app;
  }

  /** Opens an address and answers what every screen needs. */
  static async openLoaded(url: string): Promise<AppHarness> {
    const app = await AppHarness.open(url);
    await app.answer('/api/clients', clients);
    await app.answer('/api/market', market);
    return app;
  }

  /** Opens the portfolio of Client A in the latest month, with everything loaded. */
  static async openReport(): Promise<AppHarness> {
    const app = await AppHarness.openLoaded('/portfolio');
    await app.answer('/api/clients/a/attribution?month=2026-02', report);
    await app.answer('/api/clients/a/explanation?month=2026-02', explanation);
    await app.answer('/api/clients/a/history', history);
    return app;
  }

  get url(): string {
    return this.router.url;
  }

  /** The visible text with single spaces. */
  get text(): string {
    return textOf(this.page);
  }

  async answer(url: string, body: object | null): Promise<void> {
    this.http.expectOne(url).flush(body);
    await this.settle();
  }

  async fail(url: string): Promise<void> {
    this.http.expectOne(url).error(new ProgressEvent('error'));
    await this.settle();
  }

  /** Waits for a screen that is still loading, and then a few rounds until the page is up to date. */
  async settle(): Promise<void> {
    await this.rounds(1);
    while (this.router.currentNavigation()) {
      await this.rounds(1);
    }
    await this.rounds(3);
  }

  private async rounds(count: number): Promise<void> {
    for (let round = 0; round < count; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      TestBed.tick();
    }
  }

  find<T extends HTMLElement = HTMLElement>(selector: string): T {
    const found = this.page.querySelector<T>(selector);
    if (!found) {
      throw new Error(`Nothing on the page matches "${selector}"`);
    }
    return found;
  }

  findAll<T extends HTMLElement = HTMLElement>(selector: string): T[] {
    return Array.from(this.page.querySelectorAll<T>(selector));
  }

  /** The names that head the rows of the table, from top to bottom. */
  get rows(): string[] {
    return this.findAll('tbody th').map(textOf);
  }

  /** Finds a button by its text or by its accessible name. */
  button(name: string): HTMLButtonElement {
    const found = this.findAll<HTMLButtonElement>('button').find(
      (b) => textOf(b) === name || b.getAttribute('aria-label') === name,
    );
    if (!found) {
      throw new Error(`No button "${name}"`);
    }
    return found;
  }

  async click(name: string): Promise<void> {
    this.button(name).click();
    await this.settle();
  }

  async type(selector: string, value: string): Promise<void> {
    await this.enter(selector, value, 'input');
  }

  async choose(selector: string, value: string): Promise<void> {
    await this.enter(selector, value, 'change');
  }

  async press(target: HTMLElement | Document, key: string, options = {}): Promise<void> {
    target.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, ...options }));
    await this.settle();
  }

  private async enter(selector: string, value: string, event: string): Promise<void> {
    const field = this.find<HTMLInputElement>(selector);
    field.value = value;
    field.dispatchEvent(new Event(event));
    await this.settle();
  }
}

export function textOf(element: Element): string {
  return element.textContent?.replace(/\s+/g, ' ').trim() ?? '';
}
