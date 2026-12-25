import { api, ApiError } from '../api.js';
import { h, keyedList } from '../dom.js';
import { amountField, clearMessages, field, formMessage, onPay, onSubmit, readAmount, walletNumberField } from '../forms.js';
import { formatAmount, formatMoment, formatMoney, formatWalletNumber, parseAmount } from '../format.js';
import { language, t } from '../i18n.js';
import { amountCell, columns, sheet, withdrawalProgress } from '../layout.js';

/** An account at the test bank, for everybody who only wants to see how it works. */
const EXAMPLE_IBAN = 'TR45 0099 9000 0000 0000 0000 01';

// Kept outside the panel, so that the same slip is in front after another wallet or language has been chosen.
let slipInFront = 'send';

/** Everything about one wallet: what is in it, the ways to move money, and its history. */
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
      h('div', { class: 'side' }, slipBox(wallet, onMoneyMoved), notifications),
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

/** The ways to move money, as index cards: one of them is in front, and the tabs of the others stick out. */
function slipBox(wallet, onMoneyMoved) {
  const slips = [
    { name: 'send', label: t('send.tab'), form: sendForm(wallet, onMoneyMoved) },
    { name: 'deposit', label: t('deposit.tab'), form: depositForm(wallet) },
    { name: 'withdraw', label: t('withdraw.tab'), form: withdrawForm(wallet, onMoneyMoved) },
  ];
  const tabs = slips.map(({ name, label }) =>
    h('button', { class: 'tab', type: 'button', 'data-testid': `slip-${name}`, onclick: () => bringToFront(name) }, label));

  function bringToFront(chosen) {
    slipInFront = chosen;
    slips.forEach(({ name, form }, index) => {
      form.hidden = name !== chosen;
      tabs[index].setAttribute('aria-pressed', String(name === chosen));
    });
  }

  bringToFront(slipInFront);
  return h('div', {}, h('div', { class: 'tabs', role: 'group', 'aria-label': t('wallet.slips') }, tabs), slips.map(({ form }) => form));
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

/** Leads to the bank. Nothing is in the wallet before the bank has said that the customer has paid. */
function depositForm(wallet) {
  const form = h('form', { class: 'slip' },
    h('h2', {}, t('deposit.title')),
    amountField(wallet.currency, { 'data-testid': 'deposit-amount' }),
    h('button', { class: 'button', 'data-testid': 'deposit-submit' }, t('deposit.submit')),
    formMessage('deposit-message'),
    h('p', { class: 'hint' }, t('deposit.hint')));

  onSubmit(form, async ({ amount }) => {
    const { paymentPage } = await api.startTopUp(wallet.id, readAmount(amount));
    location.assign(`${paymentPage}&lang=${language.current}`);
  });
  return form;
}

/** The money leaves the wallet at once. What the bank has made of it shows later, in the statement. */
function withdrawForm(wallet, onMoneyMoved) {
  const useExample = () => {
    form.elements.iban.value = EXAMPLE_IBAN;
    form.dispatchEvent(new Event('input'));
    clearMessages(form);
    form.elements.amount.focus();
  };

  const form = h('form', { class: 'slip' },
    h('h2', {}, t('withdraw.title')),
    field({ label: t('field.iban'), name: 'iban', autocomplete: 'off', placeholder: 'TR00 0000 0000 0000 0000 0000 00', 'data-testid': 'withdraw-iban' }),
    amountField(wallet.currency, { 'data-testid': 'withdraw-amount' }),
    h('button', { class: 'button', 'data-testid': 'withdraw-submit' }, t('withdraw.submit')),
    formMessage('withdraw-message'),
    h('p', { class: 'hint' },
      t('withdraw.hint'), ' ',
      h('button', { class: 'link', type: 'button', 'data-testid': 'withdraw-example', onclick: useExample }, t('withdraw.example'))));

  onPay(form, async ({ iban, amount }, idempotencyKey) => {
    const receipt = await api.withdraw(wallet.id, { iban, amount: readAmount(amount) }, idempotencyKey);
    onMoneyMoved();
    return t('withdraw.done', { amount: formatMoney(receipt.amount, receipt.currency) });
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
      if (fresh.length === newestPage.lines.length) {
        ({ lines, nextCursor } = newestPage);
      } else {
        // An entry never changes, but what has become of a withdrawal does.
        const latest = new Map(newestPage.lines.map((line) => [line.entryId, line]));
        lines = [...fresh, ...lines.map((line) => latest.get(line.entryId) ?? line)];
      }
      render();
    },
  };
}

const statementLine = (line) =>
  h('tr', { 'data-testid': 'statement-line' },
    h('td', { class: 'moment' }, formatMoment(line.postedAt)),
    h('td', {}, h('span', { 'data-testid': 'line-title' }, titleOf(line)), line.description && h('span', { class: 'hint', 'data-testid': 'line-description' }, line.description), line.type === 'Withdrawal' && withdrawalProgress(line)),
    amountCell(line.amount, { 'data-testid': 'line-amount' }),
    h('td', { class: 'number is-secondary', 'data-testid': 'line-balance' }, formatAmount(line.balanceAfter)));

function titleOf({ type, counterparty: name, amount }) {
  if (type === 'Reversal') return t('statement.reversal');
  if (type === 'Withdrawal') return t('statement.withdrawal');
  if (type === 'Return') return t('statement.return');
  if (name === null) return t('statement.deposit');
  return amount < 0 ? t('statement.sent', { name }) : t('statement.received', { name });
}
