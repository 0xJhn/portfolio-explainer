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
    http.expectOne('/api/months').flush(['2026-10', '2026-11']);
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
