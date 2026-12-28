import { AppHarness, textOf } from '../../testing/app-harness';

const tickers = (app: AppHarness) => app.findAll('.pick .ticker').map(textOf);

describe('Market page', () => {
  it('opens on the instrument in the address and says whether its prices are real', async () => {
    const app = await AppHarness.openLoaded('/market?instrument=ASML');
    expect(textOf(app.find('.quote'))).toContain('Invented prices.');

    app
      .findAll('.pick')
      .find((b) => b.textContent?.includes('BTC'))!
      .click();
    await app.settle();
    expect(app.url).toBe('/market?instrument=BTC');
    expect(textOf(app.find('.quote'))).toContain('Real prices.');
  });

  it('lists the biggest gain first and can show one type only', async () => {
    const app = await AppHarness.openLoaded('/market');
    expect(tickers(app)).toEqual(['ASML', 'SHELL', 'BTC']);

    await app.click('Crypto');
    expect(tickers(app)).toEqual(['BTC']);
  });

  it('goes to the month of the cell that you click', async () => {
    const app = await AppHarness.openLoaded('/market');
    const strip = app.find('app-heat-strip svg');
    strip.getBoundingClientRect = () => ({ left: 0, width: 300 }) as DOMRect;
    strip.dispatchEvent(new MouseEvent('click', { clientX: 150 }));
    await app.settle();

    expect(app.url).toBe('/market?month=2026-01');
  });
});
