import { direction, monthName, price, signedMoney, signedPercent } from './format';

describe('Formatting', () => {
  it('gives changes a sign, but not when they round to zero', () => {
    expect(signedPercent(4.04)).toBe('+4.0%');
    expect(signedPercent(-4.04)).toBe('−4.0%');
    expect(signedPercent(-0.04)).toBe('0.0%');
    expect(signedMoney(-1234.4)).toBe('−€1,234');
  });

  it('has no colour for a change that shows as zero', () => {
    expect(direction(0.04)).toBe('');
    expect(direction(0.06)).toBe('gain');
    expect(direction(-0.06)).toBe('loss');
  });

  it('shows small prices with more digits than large ones', () => {
    expect(price(54_653.2)).toBe('€54,653');
    expect(price(0.1352)).toBe('€0.1352');
  });

  it('names months', () => {
    expect(monthName('2026-11')).toBe('November 2026');
  });
});
