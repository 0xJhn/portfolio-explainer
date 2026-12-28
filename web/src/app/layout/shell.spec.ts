import { AppHarness, textOf } from '../testing/app-harness';

describe('Shell', () => {
  it.each([
    { origin: 'Real', expected: 'are real month-end closes. Stock and bond prices are invented' },
    { origin: 'SampleAfterFailure', expected: 'could not be loaded, so all prices are invented' },
    { origin: 'Sample', expected: 'Fictional clients and invented prices' },
  ])('says which prices are real: $origin', async ({ origin, expected }) => {
    const app = await AppHarness.open('/portfolio');
    await app.answer('/api/prices', { origin });

    expect(textOf(app.find('app-data-notice'))).toContain(expected);
  });

  it('claims nothing about the prices when it does not know', async () => {
    const app = await AppHarness.open('/portfolio');
    await app.fail('/api/prices');

    const notice = textOf(app.find('app-data-notice'));
    expect(notice).toContain('Fictional clients.');
    expect(notice).not.toMatch(/real|invented/);
  });

  it('says so when the API cannot be reached, and tries again', async () => {
    const app = await AppHarness.open('/portfolio');
    await app.fail('/api/clients');
    await app.fail('/api/market');
    expect(textOf(app.find('[role=alert]'))).toContain('The data could not be loaded');

    await app.click('Try again');
    app.http.expectOne('/api/clients');
    app.http.expectOne('/api/market');
  });

  it('keeps the month when you go to another screen', async () => {
    const app = await AppHarness.openLoaded('/market?month=2026-01&instrument=ASML');
    app.findAll('nav a')[1].click();
    await app.settle();

    expect(app.url).toBe('/clients?month=2026-01');
  });

  it('finds a client from the keyboard', async () => {
    const app = await AppHarness.openLoaded('/market');
    await app.press(document, 'k', { ctrlKey: true });
    await app.type('[role=combobox]', 'client b');
    expect(app.findAll('[role=option]').length).toBe(1);

    await app.press(app.find('[role=combobox]'), 'Enter');
    expect(app.url).toBe('/portfolio/b');
    expect(app.page.querySelector('dialog')).toBeNull();
  });
});
