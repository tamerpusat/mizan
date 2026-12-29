import { api, ApiError } from '../api.js';
import { h, keyedList } from '../dom.js';
import { formatAmount, formatMoment, formatMoney, formatRecent, formatWalletNumber } from '../format.js';
import { t } from '../i18n.js';
import { columns, sheet, stamp } from '../layout.js';
import { autoRefresh } from '../refresh.js';
import { reasonDialog } from './reason-dialog.js';

/** Adding all of it up costs something, and there is only something new when the bank has said something. */
const BETWEEN_LOOKS = 30_000;

/** How often to look whether the bank has answered, and when to stop waiting for that. */
const PAUSE = 500;
const PATIENCE = 15_000;

/** What the bank has forgotten to report is booked as soon as it has answered. After this time, that is done. */
const A_MOMENT = 2000;

/**
 * The trial balance proves that the ledger agrees with itself. This proves that it agrees with the bank, too. The bank is asked
 * every night, and whenever somebody does not want to wait that long.
 */
export function bankSection(onMoneyMoved) {
  let latest = null;
  let isAsking = false;

  const status = h('p', { class: 'hint', role: 'status', 'data-testid': 'bank-status' }, t('operations.calculating'));
  const button = h('button', { class: 'button is-quiet', type: 'button', 'data-testid': 'ask-bank', onclick: ask }, t('bank.ask'));
  const accounts = h('tbody', {});
  const showAccounts = keyedList(accounts, ({ currency }) => currency, accountLine);
  const verdict = h('div', {});

  const takingBack = reasonDialog('taking-back', {
    title: t('takingBack.title'),
    input: { label: t('field.reason'), name: 'reason', maxlength: '140' },
    submit: t('takingBack.submit'),
  });
  const explanation = reasonDialog('explanation', {
    title: t('explanation.title'),
    input: { label: t('field.note'), name: 'note', maxlength: '500' },
    submit: t('explanation.submit'),
  });
  const lines = h('tbody', {});
  const showDifferences = keyedList(lines, ({ reference }) => reference, (difference) => differenceLine(difference, { takeBack, explain }));
  const differences = h('div', { class: 'to-decide', hidden: true },
    sheet(t('bank.differences'), h('table', {},
      columns(t('column.wallet'), t('column.disagreement'), t('column.since'), t('column.decision')),
      lines)));

  const live = autoRefresh(api.bank, show, t('app.connectionLost'), BETWEEN_LOOKS);
  live.refresh();

  function show(comparison) {
    const text = verdictOn(comparison);
    if (verdict.textContent !== text) verdict.replaceChildren(stamp(comparison.isExplained, text, 'bank-stamp'));

    latest = comparison;
    showAccounts(comparison.accounts);
    showDifferences(comparison.differences);
    differences.hidden = comparison.differences.length === 0;
    if (!isAsking) sayHowFar();
  }

  function sayHowFar() {
    status.textContent = latest.knownUntil === null ? t('bank.unknown') : t('bank.known', { time: formatRecent(latest.knownUntil) });
  }

  /** The bank tells one service what it has booked, and that one tells the ledger. So this takes a moment. */
  async function ask() {
    const before = latest?.knownUntil;
    const deadline = Date.now() + PATIENCE;
    isAsking = true;
    button.disabled = true;
    status.textContent = t('bank.asking');
    try {
      await api.askBank();
      while (latest?.knownUntil === before && Date.now() < deadline) {
        await new Promise((resolve) => { setTimeout(resolve, PAUSE); });
        await live.refresh();
      }
      if (latest?.knownUntil === before) {
        status.textContent = t('bank.noAnswer');
      } else {
        sayHowFar();
        setTimeout(live.refresh, A_MOMENT);
      }
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;
      status.textContent = error.message;
    } finally {
      isAsking = false;
      button.disabled = false;
    }
  }

  function takeBack({ reference, inLedger, currency }) {
    takingBack.open(t('takingBack.text', { amount: formatMoney(inLedger, currency) }), async (reason) => {
      await api.reverse(reference, reason);
      await Promise.all([live.refresh(), onMoneyMoved()]);
    });
  }

  function explain(difference) {
    explanation.open(`${amountsOf(difference)} ${t('explanation.text')}`, async (note) => {
      await api.explain(difference.reference, note);
      await live.refresh();
    });
  }

  return {
    element: h('section', { class: 'bank' },
      h('div', { class: 'section-head' }, h('div', {}, h('h2', {}, t('bank.title')), status), button),
      live.notice,
      h('div', { class: 'printout' },
        sheet(t('bank.title'), h('table', {},
          columns(
            t('column.currency'),
            [t('column.atBank'), 'number'],
            [t('column.inLedger'), 'number'],
            [t('column.difference'), 'number']),
          accounts)),
        verdict),
      differences,
      takingBack.element,
      explanation.element),
    stop: live.stop,
  };
}

function verdictOn({ differences, isExplained }) {
  if (differences.length === 0) return t('stamp.agrees');
  return isExplained ? t('stamp.explained') : t('stamp.differs');
}

const accountLine = ({ currency, atBank, inLedger, difference }) =>
  h('tr', { 'data-testid': 'bank-account' },
    h('th', { scope: 'row' }, currency),
    h('td', { class: 'number' }, formatAmount(atBank)),
    h('td', { class: 'number' }, formatAmount(inLedger)),
    h('td', { class: 'number' }, formatAmount(difference)));

function differenceLine(difference, { takeBack, explain }) {
  const { reference, happenedAt, text, walletNumber, ownerName, isMissingAtBank, note } = difference;
  const about = { type: 'button', 'aria-describedby': `difference-${reference}` };

  return h('tr', { 'data-testid': 'bank-difference' },
    h('td', { id: `difference-${reference}` },
      walletNumber && h('span', { class: 'figure', 'data-testid': 'difference-wallet' }, formatWalletNumber(walletNumber)),
      h('span', { class: walletNumber && 'hint' }, ownerName ?? text ?? t('difference.unknown'))),
    h('td', {},
      h('span', { 'data-testid': 'difference-meaning' }, meaningOf(difference)),
      h('span', { class: 'hint' }, amountsOf(difference)),
      // As it stands on the statement: the bank has no room for the hyphens.
      h('span', { class: 'hint' }, t('difference.reference', { reference: reference.replaceAll('-', '') })),
      note && h('span', { class: 'note', 'data-testid': 'difference-note' }, note)),
    h('td', { class: 'moment' }, formatMoment(happenedAt)),
    h('td', {}, h('div', { class: 'decision' }, h('div', { class: 'actions' },
      isMissingAtBank && h('button', { class: 'button', 'data-testid': 'take-back', onclick: () => takeBack(difference), ...about }, t('takingBack.action')),
      h('button', { class: 'button is-quiet', 'data-testid': 'explain', onclick: () => explain(difference), ...about }, t('explanation.action'))))));
}

const amountsOf = ({ atBank, inLedger, currency }) =>
  t('difference.amounts', { atBank: formatMoney(atBank, currency), inLedger: formatMoney(inLedger, currency) });

function meaningOf({ atBank, inLedger }) {
  if (atBank !== 0 && inLedger !== 0) return t('difference.otherAmount');
  if (atBank !== 0) return atBank > 0 ? t('difference.notBooked') : t('difference.notKnown');
  return inLedger > 0 ? t('difference.notReceived') : t('difference.notPaidOut');
}
