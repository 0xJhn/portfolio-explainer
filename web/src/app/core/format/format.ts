const LOCALE = 'en-IE';

/** A real minus sign is as wide as a plus, so columns of figures line up. */
function format(value: number, options: Intl.NumberFormatOptions): string {
  return new Intl.NumberFormat(LOCALE, options).format(value).replace('-', '−');
}

const euros = { style: 'currency', currency: 'EUR' } as const;

export function money(value: number): string {
  return format(value, { ...euros, maximumFractionDigits: 0 });
}

export function signedMoney(value: number): string {
  return format(value, { ...euros, maximumFractionDigits: 0, signDisplay: 'exceptZero' });
}

/** Short enough for an axis or a headline, such as €3.28M. */
export function compactMoney(value: number): string {
  return format(value, { ...euros, notation: 'compact', maximumSignificantDigits: 3 });
}

/** Cheap coins need more decimals than expensive ones. */
export function price(value: number): string {
  const digits = value >= 1000 ? 0 : value >= 1 ? 2 : 4;
  return format(value, { ...euros, minimumFractionDigits: digits, maximumFractionDigits: digits });
}

export function signedNumber(value: number): string {
  return format(value, {
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
    signDisplay: 'exceptZero',
  });
}

export function signedPercent(value: number): string {
  return `${signedNumber(value)}%`;
}

export function percent(value: number): string {
  return `${format(value, { maximumFractionDigits: 0 })}%`;
}

/** The direction as shown: what rounds to 0.0 has none. */
export function direction(value: number): 'gain' | 'loss' | '' {
  return value >= 0.05 ? 'gain' : value <= -0.05 ? 'loss' : '';
}

export function monthName(month: string, style: 'long' | 'short' = 'long'): string {
  return new Intl.DateTimeFormat(LOCALE, {
    month: style,
    year: 'numeric',
    timeZone: 'UTC',
  }).format(new Date(`${month}-01T00:00:00Z`));
}

export function longDate(date: string): string {
  return new Intl.DateTimeFormat(LOCALE, { dateStyle: 'long', timeZone: 'UTC' }).format(
    new Date(`${date}T00:00:00Z`),
  );
}
