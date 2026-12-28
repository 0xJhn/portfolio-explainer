import { AppHarness, textOf } from '../../testing/app-harness';
import { explanation, report } from '../../testing/test-data';

describe('Portfolio page', () => {
  it('opens on the first client and the latest month', async () => {
    const app = await AppHarness.openReport();

    expect(textOf(app.find('.figure'))).toBe('−3.0%');
    expect(app.text).toContain('Coin moved it most, by −4.0 points.');
    expect(textOf(app.find('.explanation'))).toBe('Coin fell and Fund rose.');
    expect(app.rows).toEqual(['Coin', 'Fund']);
    expect(app.text).toContain(
      'Start of month: closing prices of 31 January 2026. End of month: closing prices of 28 February 2026.',
    );
  });

  it.each([
    { source: 'template', fallback: null, expected: 'No AI model is connected' },
    { source: 'some-model', fallback: null, expected: 'Written by AI (some-model)' },
    {
      source: 'template',
      fallback: 'UnknownFigures',
      expected: 'figures that were not calculated',
    },
    { source: 'template', fallback: 'WrongDirection', expected: 'something rose when it fell' },
    { source: 'template', fallback: 'Unavailable', expected: 'the AI model did not respond' },
  ])('says who wrote the explanation: $expected', async ({ source, fallback, expected }) => {
    const app = await AppHarness.openLoaded('/portfolio');
    await app.answer('/api/clients/a/attribution?month=2026-02', report);
    await app.answer('/api/clients/a/explanation?month=2026-02', {
      ...explanation,
      source,
      fallback,
    });

    expect(app.text).toContain(expected);
    // Only a text by the AI went through the checks.
    expect(app.text.includes('Figures checked')).toBe(source !== 'template');
  });

  it('walks from zero to the total, with the cause of the result first', async () => {
    const app = await AppHarness.openReport();
    const bars = app.findAll('app-bridge-chart li').map((bar) => ({
      name: textOf(bar.querySelector('.ticker')!),
      value: textOf(bar.querySelector('.value')!),
      low: Number(bar.style.getPropertyValue('--low')),
      size: Number(bar.style.getPropertyValue('--size')),
    }));

    // The chart runs from −4 to 0, so one point is a quarter of its height.
    expect(bars).toEqual([
      { name: 'COIN', value: '−4.0', low: 0, size: 100 },
      { name: 'FUND', value: '+1.0', low: 0, size: 25 },
      { name: 'Total', value: '−3.0', low: 25, size: 75 },
    ]);
  });

  it('explains what a point is worth', async () => {
    const app = await AppHarness.openReport();

    expect(textOf(app.find('app-bridge-chart .heading'))).toContain(
      'One point is 1% of the starting value, here €1,000.',
    );
  });

  it('lights up a holding everywhere when you point at its name', async () => {
    const app = await AppHarness.openReport();
    app.find('.explanation .holding').dispatchEvent(new Event('pointerenter'));
    await app.settle();

    expect(textOf(app.find('app-bridge-chart .lit .ticker'))).toBe('COIN');
    expect(textOf(app.find('tbody tr.lit th'))).toBe('Coin');
    expect(textOf(app.find('.details'))).toContain('exchange rate +€100');
  });

  it('puts another client in the address and loads their report', async () => {
    const app = await AppHarness.openLoaded('/portfolio?month=2026-01');
    await app.choose('.client', 'b');

    expect(app.url).toBe('/portfolio/b?month=2026-01');
    app.http.expectOne('/api/clients/b/attribution?month=2026-01');
    app.http.expectOne('/api/clients/b/explanation?month=2026-01');
    app.http.expectOne('/api/clients/b/history');
  });

  it('groups the months by year, newest first', async () => {
    const app = await AppHarness.openLoaded('/portfolio');
    const groups = app.findAll<HTMLOptGroupElement>('optgroup');

    expect(groups.map((g) => g.label)).toEqual(['2026', '2025']);
    expect(groups[0].querySelector('option')?.value).toBe('2026-02');
    expect(app.button('Next month').disabled).toBe(true);
  });

  it('keeps the last report on the page while another month loads', async () => {
    const app = await AppHarness.openReport();
    await app.press(app.find('[role=slider]'), 'ArrowLeft');

    expect(app.url).toBe('/portfolio?month=2026-01');
    expect(textOf(app.find('.figure'))).toBe('−3.0%');
    expect(app.page.querySelector('.explanation')).toBeNull();

    await app.answer('/api/clients/a/attribution?month=2026-01', { ...report, returnPercent: 2 });
    expect(textOf(app.find('.figure'))).toBe('+2.0%');
    // After a gain, the holding that caused it comes first.
    expect(app.rows).toEqual(['Fund', 'Coin']);
  });

  it('keeps the figures when only the explanation fails', async () => {
    const app = await AppHarness.openLoaded('/portfolio');
    await app.answer('/api/clients/a/attribution?month=2026-02', report);
    await app.fail('/api/clients/a/explanation?month=2026-02');

    expect(textOf(app.find('.figure'))).toBe('−3.0%');
    expect(app.text).toContain('The explanation could not be loaded');
  });

  it('says so when the client in the address does not exist', async () => {
    const app = await AppHarness.openLoaded('/portfolio/gone');
    app.http
      .expectOne('/api/clients/gone/attribution?month=2026-02')
      .flush({}, { status: 404, statusText: 'Not Found' });
    await app.settle();

    expect(textOf(app.find('[role=alert]'))).toContain('This client does not exist');
  });
});
