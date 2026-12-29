import { api } from '../api.js';
import { h, keyedList } from '../dom.js';
import { formMessage, onSubmit, showSuccess } from '../forms.js';
import { formatMoment, formatMoney, formatWalletNumber } from '../format.js';
import { t } from '../i18n.js';
import { columns, sheet } from '../layout.js';
import { autoRefresh } from '../refresh.js';

/**
 * The wallets that the risk service finds suspicious, with a decision to make about each of them. Like the
 * notifications, they come from a service of their own: when it is away, everything else on the screen goes on.
 */
export function casesSection() {
  const body = h('tbody', {});
  const showLines = keyedList(body, ({ id }) => id, (suspicion) => caseLine(suspicion, onDecided));
  const paper = sheet(t('cases.title'), h('table', {},
    columns(t('column.wallet'), t('column.suspicion'), t('column.since'), t('column.decision')),
    body));
  const empty = h('p', { class: 'hint', hidden: true, 'data-testid': 'no-cases' }, t('cases.empty'));

  const live = autoRefresh(api.cases, (cases) => {
    showLines(cases);
    paper.hidden = cases.length === 0;
    empty.hidden = cases.length > 0;
  }, t('cases.unavailable'));
  live.notice.dataset.testid = 'cases-notice';
  paper.hidden = true;
  live.refresh();

  const element = h('section', { class: 'cases to-decide' },
    h('h2', {}, t('cases.title')), live.notice, formMessage('case-message'), empty, paper);

  // The line of the case disappears together with everything that is in it, so the outcome is told above.
  async function onDecided(text) {
    showSuccess(element, text);
    await live.refresh();
  }

  return { element, stop: live.stop };
}

function caseLine(suspicion, onDecided) {
  const { id, walletNumber, ownerName, currency, pattern, isUrgent, received, sent, count, openedAt } = suspicion;
  const number = formatWalletNumber(walletNumber);
  const about = { 'aria-describedby': `case-${id}` };

  const form = h('form', { class: 'decision' },
    h('div', { class: 'actions' },
      h('button', { class: 'button', value: 'confirm', 'data-testid': 'confirm-case', ...about }, isUrgent ? t('cases.keepFrozen') : t('cases.freeze')),
      h('button', { class: 'button is-quiet', value: 'dismiss', 'data-testid': 'dismiss-case', ...about }, isUrgent ? t('cases.unfreeze') : t('cases.isFine'))),
    formMessage('case-error'));

  onSubmit(form, async (_, { value }) => {
    await api.decideCase(id, value);
    await onDecided(value === 'confirm' ? t('cases.isConfirmed', { number }) : t('cases.isDismissed', { number }));
  });

  return h('tr', { 'data-testid': 'case' },
    h('td', { id: `case-${id}` },
      h('span', { class: 'figure', 'data-testid': 'case-wallet' }, number),
      h('span', { class: 'hint' }, ownerName)),
    h('td', {},
      h('span', { 'data-testid': 'case-reason' },
        t(`pattern.${pattern}`, { received: formatMoney(received, currency), sent: formatMoney(sent, currency), count })),
      isUrgent && h('span', { class: 'hint' }, t('cases.isFrozen'))),
    h('td', { class: 'moment' }, formatMoment(openedAt)),
    h('td', {}, form));
}
