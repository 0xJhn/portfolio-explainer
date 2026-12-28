import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { App } from './app';
import { AttributionReport, HoldingContribution } from './portfolio/portfolio.models';

function holding(name: string, change: number, contributionPoints: number): HoldingContribution {
  return {
    instrumentId: name,
    name,
    assetClass: 'Stock',
    startValue: 50_000,
    endValue: 50_000 + change,
    change,
    returnPercent: change / 500,
    contributionPoints,
    priceEffect: change,
    currencyEffect: 0,
  };
}

const report: AttributionReport = {
  clientId: 'a',
  clientName: 'Client A',
  baseCurrency: 'EUR',
  startDate: '2026-10-31',
  endDate: '2026-11-30',
  startValue: 100_000,
  endValue: 97_000,
  change: -3_000,
  returnPercent: -3,
  contributions: [holding('Coin', -4_000, -4), holding('Fund', 1_000, 1)],
};

describe('App', () => {
  let fixture: ComponentFixture<App>;
  let http: HttpTestingController;
  let page: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(App);
    http = TestBed.inject(HttpTestingController);
    page = fixture.nativeElement;
    TestBed.tick();
  });

  // The resources only settle after a response, so let Angular process each round.
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  async function loadLists(): Promise<void> {
    http.expectOne('/api/clients').flush([
      { id: 'a', name: 'Client A' },
      { id: 'b', name: 'Client B' },
    ]);
    http.expectOne('/api/months').flush([
      { id: '2025-12', start: '2025-11-30', end: '2025-12-31' },
      { id: '2026-10', start: '2026-09-30', end: '2026-10-31' },
      { id: '2026-11', start: '2026-10-31', end: '2026-11-30' },
    ]);
    await settle();
  }

  it('opens on the first client and the latest month', async () => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    http
      .expectOne('/api/clients/a/explanation?month=2026-11')
      .flush({ text: 'Coin fell.', source: 'template', fallback: null, rejectedFigures: [] });
    await settle();

    expect(page.querySelector('.headline')?.textContent).toContain('3.0%');
    expect(page.querySelector('.explanation')?.textContent).toContain('Coin fell.');
    expect(page.textContent).toContain('No AI model is connected');
    expect(page.querySelectorAll('tbody tr').length).toBe(2);
  });

  it.each([
    { source: 'some-model', fallback: null, expected: 'Written by AI (some-model)' },
    { source: 'template', fallback: 'UnknownFigures', expected: 'The AI text was rejected' },
    { source: 'template', fallback: 'Unavailable', expected: 'the AI model did not respond' },
  ])('says who wrote the explanation: $expected', async ({ source, fallback, expected }) => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    http
      .expectOne('/api/clients/a/explanation?month=2026-11')
      .flush({ text: 'Coin fell.', source, fallback, rejectedFigures: [] });
    await settle();

    expect(page.textContent?.replace(/\s+/g, ' ')).toContain(expected);
  });

  it.each([
    { origin: 'Real', expected: 'are real. Stock and bond prices are invented' },
    { origin: 'SampleAfterFailure', expected: 'could not be loaded, so all prices are invented' },
    { origin: 'Sample', expected: 'Fictional clients and invented prices' },
  ])('says which prices are real: $origin', async ({ origin, expected }) => {
    http.expectOne('/api/prices').flush({ origin });
    await settle();

    expect(page.querySelector('header')?.textContent?.replace(/\s+/g, ' ')).toContain(expected);
  });

  it('claims nothing about the prices when it does not know', async () => {
    http.expectOne('/api/prices').error(new ProgressEvent('error'));
    await settle();

    const header = page.querySelector('header')?.textContent;
    expect(header).toContain('Fictional clients.');
    expect(header).not.toMatch(/real|invented/);
  });

  it('draws losses left of the zero line and gains right of it', async () => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    await settle();

    const [loss, gain] = Array.from(page.querySelectorAll<HTMLElement>('.bar'));
    expect(loss.style.left).toBe('0%');
    expect(loss.style.width).toBe('80%');
    expect(gain.style.left).toBe('80%');
    expect(gain.style.width).toBe('20%');
  });

  it('loads another client when one is picked', async () => {
    await loadLists();
    const select = page.querySelector('select')!;
    select.value = 'b';
    select.dispatchEvent(new Event('change'));
    TestBed.tick();

    http.expectOne('/api/clients/b/attribution?month=2026-11');
    http.expectOne('/api/clients/b/explanation?month=2026-11');
  });

  it('groups the months by year, newest first, and shows the dates of the report', async () => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    await settle();

    const groups = Array.from(page.querySelectorAll('optgroup'));
    expect(groups.map((g) => g.label)).toEqual(['2026', '2025']);
    expect(groups[0].querySelector('option')?.value).toBe('2026-11');
    expect(page.textContent?.replace(/\s+/g, ' ')).toContain(
      'Start of month: closing prices of 31 October 2026. End of month: closing prices of 30 November 2026.',
    );
  });

  function button(label: string): HTMLButtonElement {
    const found = Array.from(page.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === label,
    );
    if (!found) throw new Error(`No button "${label}"`);
    return found;
  }

  async function click(label: string): Promise<void> {
    button(label).click();
    await settle();
  }

  function type(element: HTMLInputElement, value: string): void {
    element.value = value;
    element.dispatchEvent(new Event('input'));
  }

  function flushInstruments(): void {
    http.expectOne('/api/templates').flush([{ id: 'careful', name: 'Careful' }]);
    http.expectOne('/api/instruments?month=2026-11').flush([
      { id: 'ASML', name: 'ASML', assetClass: 'Stock', startPrice: 100 },
      { id: 'BTC', name: 'Bitcoin', assetClass: 'Crypto', startPrice: 50_000 },
    ]);
  }

  it('adds a client that starts with random holdings', async () => {
    await loadLists();
    await click('Add client');
    flushInstruments();
    http.expectOne('/api/templates/random/draft?month=2026-11').flush({
      name: 'Anna Bos',
      holdings: [{ instrumentId: 'ASML', quantity: 20 }],
    });
    await settle();

    const row = page.querySelector('.holdings li')!;
    expect(row.querySelector('select')?.value).toBe('ASML');
    expect(row.textContent).toContain('(€2,000)');

    type(row.querySelector('input')!, '30');
    await click('Add a holding');
    expect(page.querySelector('.total')?.textContent).toContain('(€13,000)');
    expect(button('Add a holding').disabled).toBe(true);

    await click('Save');
    const post = http.expectOne({ method: 'POST', url: '/api/clients' });
    expect(post.request.body).toEqual({
      name: 'Anna Bos',
      holdings: [
        { instrumentId: 'ASML', quantity: 30 },
        { instrumentId: 'BTC', quantity: 0.2 },
      ],
    });
    post.flush({ ...post.request.body, id: 'new' });
    await settle();
    http.expectOne('/api/clients').flush([
      { id: 'a', name: 'Client A' },
      { id: 'new', name: 'Anna Bos' },
    ]);
    await settle();

    expect(page.querySelector('form')).toBeNull();
    expect(page.querySelector('select')?.value).toBe('new');
    http.expectOne('/api/clients/new/attribution?month=2026-11');
  });

  it('changes a client and reloads the report', async () => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    http
      .expectOne('/api/clients/a/explanation?month=2026-11')
      .flush({ text: 'Coin fell.', source: 'template', fallback: null, rejectedFigures: [] });
    await settle();
    await click('Change');
    flushInstruments();
    http.expectOne('/api/clients/a').flush({
      id: 'a',
      name: 'Client A',
      holdings: [
        { instrumentId: 'ASML', quantity: 20 },
        { instrumentId: 'BTC', quantity: 1 },
      ],
    });
    await settle();

    await click('Remove');
    await click('Save');
    const put = http.expectOne({ method: 'PUT', url: '/api/clients/a' });
    expect(put.request.body.holdings).toEqual([{ instrumentId: 'BTC', quantity: 1 }]);
    put.flush({ ...put.request.body, id: 'a' });
    await settle();

    http.expectOne('/api/clients/a/attribution?month=2026-11');
    http.expectOne('/api/clients/a/explanation?month=2026-11');
  });

  it('shows why a client was refused and keeps the form open', async () => {
    await loadLists();
    await click('Add client');
    flushInstruments();
    http
      .expectOne('/api/templates/random/draft?month=2026-11')
      .flush({ name: 'Anna Bos', holdings: [{ instrumentId: 'ASML', quantity: 20 }] });
    await settle();
    await click('Save');
    http
      .expectOne({ method: 'POST', url: '/api/clients' })
      .flush(
        { errors: { holdings: ['Use every investment only once.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    expect(page.querySelector('form [role=alert]')?.textContent).toContain(
      'Use every investment only once.',
    );
  });

  it('deletes a client only after a confirmation', async () => {
    await loadLists();
    await click('Delete');
    http.expectNone({ method: 'DELETE', url: '/api/clients/a' });
    expect(page.querySelector('.confirm')?.textContent).toContain('Delete Client A');

    page.querySelector<HTMLButtonElement>('.confirm .primary')!.click();
    await settle();
    http.expectOne({ method: 'DELETE', url: '/api/clients/a' }).flush(null);
    await settle();

    expect(page.querySelector('select')?.value).toBe('b');
    expect(page.querySelector('.confirm')).toBeNull();
    http.expectOne('/api/clients/b/attribution?month=2026-11');
  });

  it('keeps the figures when only the explanation fails', async () => {
    await loadLists();
    http.expectOne('/api/clients/a/attribution?month=2026-11').flush(report);
    http
      .expectOne('/api/clients/a/explanation?month=2026-11')
      .flush('', { status: 500, statusText: 'Server Error' });
    await settle();

    expect(page.querySelector('.headline')).not.toBeNull();
    expect(page.textContent).toContain('The explanation could not be loaded');
  });

  it('says so when the API cannot be reached', async () => {
    http.expectOne('/api/clients').error(new ProgressEvent('error'));
    http.expectOne('/api/months').error(new ProgressEvent('error'));
    await settle();

    expect(page.querySelector('[role=alert]')?.textContent).toContain('could not be loaded');
  });
});
