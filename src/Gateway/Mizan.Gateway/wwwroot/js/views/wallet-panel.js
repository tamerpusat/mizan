import { api, ApiError } from '../api.js';
import { h, keyedList } from '../dom.js';
import { amountField, field, formMessage, onPay, readAmount, walletNumberField } from '../forms.js';
import { formatAmount, formatMoment, formatMoney, formatWalletNumber, parseAmount } from '../format.js';
import { t } from '../i18n.js';
import { amountCell, columns, sheet } from '../layout.js';

/** Everything about one wallet: what is in it, the two ways to move money, and its history. */
export function walletPanel(wallet, { onMoneyMoved, notifications }) {
  const balance = h('p', { class: 'balance', 'data-testid': 'balance' });
  const frozen = h('p', { class: 'notice', 'data-testid': 'frozen-notice', hidden: true }, t('wallet.frozen'));
  const statement = statementSheet(wallet.id);

  return {
    walletId: wallet.id,
    element: h('div', { class: 'wallet' },
      h('section', { class: 'summary' },
        h('h1', {}, t('wallet.title', wallet)),
        balance,
        frozen,
        h('p', {}, h('span', { class: 'figure', 'data-testid': 'wallet-number' }, formatWalletNumber(wallet.number)), copyButton(wallet.number)),
        h('p', { class: 'hint' }, t('wallet.hint', { limit: formatMoney(wallet.dailyTransferLimit, wallet.currency) }))),
      h('div', { class: 'slips' }, sendForm(wallet, onMoneyMoved), depositForm(wallet, onMoneyMoved), notifications),
      statement.element),
    show(latest, newestPage) {
      balance.textContent = formatMoney(latest.balance, latest.currency);
      frozen.hidden = latest.status !== 'Frozen';
      statement.show(newestPage);
    },
  };
}

/** Browsers only offer the clipboard on secure connections, so without one there is no button. */
function copyButton(text) {
  if (!navigator.clipboard) return null;

  const button = h('button', {
    class: 'link',
    type: 'button',
    onclick: async () => {
      await navigator.clipboard.writeText(text);
      button.textContent = t('wallet.copied');
      setTimeout(() => { button.textContent = t('wallet.copy'); }, 2000);
    },
  }, t('wallet.copy'));
  return button;
}

function sendForm(wallet, onMoneyMoved) {
  const preview = bookingPreview(wallet);
  const form = h('form', { class: 'slip' },
    h('h2', {}, t('send.title')),
    walletNumberField({ label: t('field.recipient'), name: 'destinationWalletNumber', 'data-testid': 'send-to' }),
    amountField(wallet.currency, { 'data-testid': 'send-amount' }),
    field({ label: t('field.description'), name: 'description', maxlength: '140', autocomplete: 'off', 'data-testid': 'send-description' }),
    preview.element,
    h('button', { class: 'button', 'data-testid': 'send-submit' }, t('send.submit')),
    formMessage('send-message'));

  form.addEventListener('input', () => preview.show(form.elements.destinationWalletNumber.value, form.elements.amount.value));

  onPay(form, async ({ destinationWalletNumber, amount, description }, idempotencyKey) => {
    const receipt = await api.transfer(
      { sourceWalletId: wallet.id, destinationWalletNumber, amount: readAmount(amount), description }, idempotencyKey);
    onMoneyMoved();
    return t('send.done', { amount: formatMoney(receipt.amount, receipt.currency) });
  });
  return form;
}

function depositForm(wallet, onMoneyMoved) {
  const form = h('form', { class: 'slip' },
    h('h2', {}, t('deposit.title')),
    amountField(wallet.currency, { 'data-testid': 'deposit-amount' }),
    h('button', { class: 'button is-quiet', 'data-testid': 'deposit-submit' }, t('deposit.submit')),
    formMessage('deposit-message'),
    h('p', { class: 'hint' }, t('deposit.hint')));

  onPay(form, async ({ amount }, idempotencyKey) => {
    const receipt = await api.deposit(wallet.id, readAmount(amount), idempotencyKey);
    onMoneyMoved();
    return t('deposit.done', { amount: formatMoney(receipt.amount, receipt.currency) });
  });
  return form;
}

/** Shows the two entries that a payment will make in the ledger, while it is being typed. */
function bookingPreview(wallet) {
  const body = h('tbody', {});
  const row = (account, amount) => h('tr', {}, h('td', {}, account), amountCell(amount));

  function show(recipient, amountText) {
    const amount = parseAmount(amountText) ?? 0;
    const number = recipient.replace(/\s/g, '').toUpperCase().slice(0, 16);
    body.replaceChildren(
      row(t('send.yourWallet', wallet), 0 - amount),
      row(number ? formatWalletNumber(number) : t('send.recipient'), amount));
  }

  show('', '');
  return {
    element: h('table', { class: 'booking', 'data-testid': 'booking-preview' },
      h('caption', {}, t('send.preview')),
      body,
      h('tfoot', {}, h('tr', {}, h('th', { scope: 'row' }, t('sum')), amountCell(0)))),
    show,
  };
}

/** The history of a wallet, newest first. News arrives at the top, older pages at the bottom. */
function statementSheet(walletId) {
  let lines = [];
  let nextCursor = null;

  const body = h('tbody', {});
  const showLines = keyedList(body, ({ entryId }) => entryId, statementLine);
  const empty = h('p', { class: 'hint' }, t('statement.empty'));
  const older = h('button', { class: 'button is-quiet', type: 'button', 'data-testid': 'load-older', hidden: true, onclick: loadOlder }, t('statement.older'));

  function render() {
    showLines(lines);
    empty.hidden = lines.length > 0;
    older.hidden = nextCursor === null;
  }

  async function loadOlder() {
    older.disabled = true;
    try {
      const page = await api.statement(walletId, nextCursor);
      lines = [...lines, ...page.lines];
      ({ nextCursor } = page);
      render();
    } catch (error) {
      // The notice at the top of the screen already says that the connection is gone.
      if (!(error instanceof ApiError)) throw error;
    } finally {
      older.disabled = false;
    }
  }

  return {
    element: h('section', { class: 'statement' },
      h('h2', {}, t('statement.title')),
      sheet(t('statement.title'), h('table', {},
        columns(t('column.date'), t('column.details'), [t('column.amount'), 'number'], [t('column.balance'), 'number is-secondary']),
        body)),
      empty,
      older),
    show(newestPage) {
      const known = new Set(lines.map(({ entryId }) => entryId));
      const fresh = newestPage.lines.filter(({ entryId }) => !known.has(entryId));

      // Nothing in common with what is shown: the first load, or more news than fits on one page.
      if (fresh.length === newestPage.lines.length) ({ lines, nextCursor } = newestPage);
      else lines = [...fresh, ...lines];
      render();
    },
  };
}

const statementLine = (line) =>
  h('tr', { 'data-testid': 'statement-line' },
    h('td', { class: 'moment' }, formatMoment(line.postedAt)),
    h('td', {}, h('span', { 'data-testid': 'line-title' }, titleOf(line)), line.description && h('span', { class: 'hint', 'data-testid': 'line-description' }, line.description)),
    amountCell(line.amount, { 'data-testid': 'line-amount' }),
    h('td', { class: 'number is-secondary', 'data-testid': 'line-balance' }, formatAmount(line.balanceAfter)));

function titleOf({ type, counterparty: name, amount }) {
  if (type === 'Reversal') return t('statement.reversal');
  if (name === null) return t('statement.deposit');
  return amount < 0 ? t('statement.sent', { name }) : t('statement.received', { name });
}
