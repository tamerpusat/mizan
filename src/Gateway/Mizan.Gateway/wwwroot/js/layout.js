import { h } from './dom.js';
import { formatChange } from './format.js';
import { LANGUAGES, language, t } from './i18n.js';
import { session } from './session.js';

export const wordmark = (className = '') => h('span', { class: `wordmark ${className}`, translate: 'no' }, 'mizan');

export const languageSwitch = () =>
  h('div', { class: 'languages', role: 'group', 'aria-label': t('app.language') },
    Object.keys(LANGUAGES).map((name) =>
      h('button', {
        type: 'button',
        lang: name,
        'aria-pressed': String(name === language.current),
        'data-testid': `language-${name}`,
        onclick: () => language.switchTo(name),
      }, name.toUpperCase())));

/** The frame around every screen that needs a signed-in user. */
export const page = (...content) =>
  h('div', { class: 'page' },
    h('header', { class: 'topbar' },
      wordmark(),
      h('span', { class: 'topbar-user', 'data-testid': 'current-user' },
        session.user.role === 'Operator' ? t('app.operator') : session.user.fullName),
      languageSwitch(),
      h('button', { class: 'button is-quiet', type: 'button', 'data-testid': 'sign-out', onclick: () => session.signOut() }, t('app.signOut'))),
    h('main', {}, ...content));

/** A table on continuous printer paper: green bars to keep the eye on the line, holes along the edges. */
export const sheet = (label, table) =>
  h('div', { class: 'sheet' }, h('div', { class: 'sheet-scroll', role: 'region', 'aria-label': label, tabindex: '0' }, table));

/** The head of a table. A column is either a plain name, or a name with the class of its cells. */
export const columns = (...names) =>
  h('thead', {}, h('tr', {}, names.map((column) => {
    const [name, className] = [column].flat();
    return h('th', { scope: 'col', class: className }, name);
  })));

export const amountCell = (value, attributes) =>
  h('td', { class: value < 0 ? 'number is-negative' : 'number', ...attributes }, formatChange(value));

/** What the bank has made of a withdrawal so far. */
export function withdrawalProgress({ followUp }) {
  let text = t('withdrawal.pending');
  if (followUp === 'Payout') text = t('withdrawal.arrived');
  if (followUp === 'Return') text = t('withdrawal.returned');
  return h('span', { class: 'hint', 'data-testid': 'withdrawal-progress' }, text);
}

export const stamp = (isBalanced) =>
  h('strong', { class: isBalanced ? 'stamp' : 'stamp is-alarm', 'data-testid': 'stamp' },
    isBalanced ? t('stamp.balanced') : t('stamp.outOfBalance'));
