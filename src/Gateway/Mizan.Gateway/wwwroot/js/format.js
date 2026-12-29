import { LANGUAGES, language } from './i18n.js';

const formatters = Object.fromEntries(Object.entries(LANGUAGES).map(([name, locale]) => [name, {
  amount: new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
  date: new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }),
  timeOfDay: new Intl.DateTimeFormat(locale, { timeStyle: 'short' }),
  time: new Intl.DateTimeFormat(locale, { timeStyle: 'medium' }),
}]));

const format = (kind, value) => formatters[language.current][kind].format(value);

/** -1234.5 becomes "−1.234,50" in Turkish and "−1,234.50" in English, with a real minus sign. */
export const formatAmount = (value) => format('amount', value).replace('-', '\u2212');

/** Like formatAmount, but marks money that came in with a plus. */
export const formatChange = (value) => (value > 0 ? '+' : '') + formatAmount(value);

export const formatMoney = (value, currency) => `${formatAmount(value)} ${currency}`;

/** A date and a time. Where space is short, the line breaks between the two and nowhere else. */
export function formatMoment(value) {
  const moment = new Date(value);
  return `${format('date', moment).replaceAll(' ', '\u00a0')} ${format('timeOfDay', moment)}`;
}

export const formatTime = (value) => format('time', new Date(value));

/** For what was today, the seconds say more than the date. */
export const formatRecent = (value) =>
  new Date(value).toDateString() === new Date().toDateString() ? formatTime(value) : formatMoment(value);

/** Groups a wallet number in fours, the way it is easiest to read out. */
export const formatWalletNumber = (value) => value.replace(/(.{4})(?=.)/g, '$1 ');

/**
 * Reads "250,75" as well as "250.75", and returns null for everything else. That includes "1.250":
 * in one language it means a thousand and in the other a bit more than one, so it is safer to ask.
 */
export function parseAmount(text) {
  const match = /^(\d+)(?:[.,](\d{1,2}))?$/.exec(text.trim());
  return match && Number(`${match[1]}.${match[2] ?? 0}`);
}
