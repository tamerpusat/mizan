import { api, ApiError } from '../api.js';
import { h, keyedList } from '../dom.js';
import { clearMessages, field, formMessage, onSubmit, refuse, showSuccess, walletNumberField } from '../forms.js';
import { formatAmount, formatMoment, formatMoney, formatTime, formatWalletNumber } from '../format.js';
import { t } from '../i18n.js';
import { columns, page, sheet, stamp, withdrawalProgress } from '../layout.js';
import { autoRefresh } from '../refresh.js';
import { casesSection } from './cases.js';

/** The back office: proof that the books balance, and the tools to put a mistake right. */
export function operationsView() {
  const trialBalance = trialBalanceSection();
  const dialog = reversalDialog(async () => { await Promise.all([trialBalance.refresh(), transactions.refresh()]); });
  const transactions = transactionSection(dialog.open);
  const cases = casesSection();

  trialBalance.refresh();
  transactions.refresh();
  return {
    title: t('operations.title'),
    element: page(
      transactions.notice, trialBalance.element, cases.element, transactions.element, freezeForm(), dialog.element),
    stop() {
      transactions.stop();
      cases.stop();
    },
  };
}

/** Adds up the whole ledger, so it is calculated on request and not every few seconds. */
function trialBalanceSection() {
  const body = h('tbody', {});
  const showLines = keyedList(body, ({ currency }) => currency, trialBalanceLine);
  const verdict = h('div', {});
  const status = h('p', { class: 'hint', role: 'status', 'data-testid': 'trial-balance-status' }, t('operations.calculating'));

  async function refresh() {
    try {
      const { lines, isBalanced, calculatedAt } = await api.trialBalance();
      showLines(lines);
      verdict.replaceChildren(stamp(isBalanced));
      status.textContent = t('operations.calculated', { time: formatTime(calculatedAt) });
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;
      status.textContent = error.message;
    }
  }

  const element = h('section', { class: 'trial-balance' },
    h('div', { class: 'section-head' },
      h('div', {}, h('h1', {}, t('operations.title')), status),
      h('button', { class: 'button is-quiet', type: 'button', 'data-testid': 'recalculate', onclick: refresh }, t('operations.recalculate'))),
    h('div', { class: 'printout' },
      sheet(t('operations.title'), h('table', {},
        columns(
          t('column.currency'),
          [t('column.debits'), 'number'],
          [t('column.credits'), 'number'],
          [t('column.difference'), 'number'],
          [t('column.held'), 'number'],
          [t('column.inTransit'), 'number'],
          [t('column.wallets'), 'number'],
          [t('column.mismatches'), 'number']),
        body)),
      verdict));

  return { element, refresh };
}

const trialBalanceLine = (line) =>
  h('tr', { 'data-testid': 'trial-balance-line' },
    h('th', { scope: 'row' }, line.currency),
    h('td', { class: 'number' }, formatAmount(line.totalDebits)),
    h('td', { class: 'number' }, formatAmount(line.totalCredits)),
    h('td', { class: 'number', 'data-testid': 'difference' }, formatAmount(line.difference)),
    h('td', { class: 'number' }, formatAmount(line.walletBalances)),
    h('td', { class: 'number', 'data-testid': 'in-transit' }, formatAmount(line.inTransit)),
    h('td', { class: 'number' }, String(line.walletCount)),
    h('td', { class: 'number', 'data-testid': 'mismatches' }, String(line.mismatchedWallets)));

function transactionSection(onReverse) {
  let walletNumber = null;

  const body = h('tbody', {});
  const showRows = keyedList(body, ({ transactionId }) => transactionId, (transaction) => transactionLine(transaction, onReverse));
  const empty = h('p', { class: 'hint', hidden: true }, t('operations.empty'));
  const live = autoRefresh(() => api.transactions(walletNumber), (transactions) => {
    showRows(transactions);
    empty.hidden = transactions.length > 0;
  });

  const showAll = h('button', { class: 'button is-quiet', type: 'button', hidden: true, onclick: () => lookUp(null) }, t('operations.showAll'));
  const form = h('form', { class: 'lookup' },
    walletNumberField({ label: t('operations.lookup'), 'data-testid': 'lookup-number' }),
    h('div', { class: 'actions' }, h('button', { class: 'button is-quiet', 'data-testid': 'lookup-submit' }, t('operations.find')), showAll),
    formMessage('lookup-message'));

  async function lookUp(number) {
    walletNumber = number;
    showAll.hidden = number === null;
    if (number === null) form.reset();
    clearMessages(form);
    await live.refresh();
  }

  onSubmit(form, async (values) => {
    const number = values.walletNumber.trim() || null;
    // Asking first means that a mistyped number is refused here and the list stays as it is.
    if (number) await api.transactions(number);
    await lookUp(number);
  });

  return {
    element: h('section', { class: 'transactions' },
      h('div', { class: 'section-head' }, h('h2', {}, t('operations.transactions')), form),
      sheet(t('operations.transactions'), h('table', {},
        columns(
          t('column.date'),
          t('column.type'),
          t('column.from'),
          t('column.to'),
          t('column.description'),
          [t('column.amount'), 'number'],
          t('column.state')),
        body)),
      empty),
    notice: live.notice,
    refresh: live.refresh,
    stop: live.stop,
  };
}

/** On which side the money is, or was, neither in a wallet nor at a bank. */
const IN_TRANSIT = { Withdrawal: 'to', Payout: 'from', Return: 'from' };

function transactionLine(transaction, onReverse) {
  const { type, fromNumber, toNumber, description, amount, currency, postedAt } = transaction;
  const account = (side, number) => {
    if (number) return h('td', { class: 'figure' }, formatWalletNumber(number));
    return h('td', { class: 'hint' }, IN_TRANSIT[type] === side ? t('inTransit') : t('bank'));
  };

  return h('tr', { 'data-testid': 'transaction' },
    h('td', { class: 'moment' }, formatMoment(postedAt)),
    h('td', {}, t(`transaction.${type}`)),
    account('from', fromNumber),
    account('to', toNumber),
    // Of a withdrawal, this is the number of an account.
    h('td', { class: type in IN_TRANSIT && 'figure', 'data-testid': 'transaction-description' }, description),
    h('td', { class: 'number' }, formatMoney(amount, currency)),
    h('td', {}, stateOf(transaction, onReverse)));
}

/** What has become of a transaction, or what can be done about it. */
function stateOf(transaction, onReverse) {
  switch (transaction.type) {
    case 'Deposit':
    case 'Transfer':
      return transaction.followUp
        ? h('span', { class: 'hint', 'data-testid': 'is-reversed' }, t('reversal.isDone'))
        : h('button', { class: 'link', type: 'button', 'data-testid': 'reverse', onclick: () => onReverse(transaction) }, t('reversal.action'));
    case 'Withdrawal':
      return withdrawalProgress(transaction);
    default:
      return null;
  }
}

function reversalDialog(onReversed) {
  let transaction = null;

  const question = h('p', {});
  const form = h('form', {},
    h('h2', { id: 'reversal-title' }, t('reversal.title')),
    question,
    field({ label: t('field.reason'), name: 'reason', maxlength: '140', autocomplete: 'off', 'data-testid': 'reversal-reason' }),
    h('div', { class: 'actions' },
      h('button', { class: 'button', 'data-testid': 'reversal-submit' }, t('reversal.submit')),
      h('button', { class: 'button is-quiet', type: 'button', onclick: () => element.close() }, t('reversal.cancel'))),
    formMessage('reversal-message'));
  const element = h('dialog', { 'aria-labelledby': 'reversal-title', 'data-testid': 'reversal-dialog' }, form);

  onSubmit(form, async ({ reason }) => {
    await api.reverse(transaction.transactionId, reason);
    element.close();
    await onReversed();
  });

  return {
    element,
    open(selected) {
      transaction = selected;
      question.textContent = t('reversal.text', { amount: formatMoney(selected.amount, selected.currency) });
      form.reset();
      clearMessages(form);
      element.showModal();
    },
  };
}

function freezeForm() {
  const form = h('form', { class: 'slip' },
    h('h2', {}, t('freeze.title')),
    h('p', { class: 'hint' }, t('freeze.hint')),
    walletNumberField({ 'data-testid': 'freeze-number' }),
    h('div', { class: 'actions' },
      h('button', { class: 'button', value: 'freeze', 'data-testid': 'freeze-submit' }, t('freeze.freeze')),
      h('button', { class: 'button is-quiet', value: 'unfreeze', 'data-testid': 'unfreeze-submit' }, t('freeze.unfreeze'))),
    formMessage('freeze-message'));

  onSubmit(form, async ({ walletNumber }, { value }) => {
    if (!walletNumber.trim()) refuse('walletNumber', 'Wallet.NumberRequired');

    if (value === 'freeze') await api.freeze(walletNumber);
    else await api.unfreeze(walletNumber);
    showSuccess(form, value === 'freeze' ? t('freeze.isFrozen') : t('freeze.isUnfrozen'));
  });
  return form;
}
