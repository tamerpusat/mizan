import { api } from '../api.js';
import { h, keyedList } from '../dom.js';
import { formMessage, onSubmit } from '../forms.js';
import { formatAmount } from '../format.js';
import { t } from '../i18n.js';
import { page } from '../layout.js';
import { autoRefresh } from '../refresh.js';
import { notificationPanel } from './notifications.js';
import { walletPanel } from './wallet-panel.js';

const CURRENCIES = ['TRY', 'USD', 'EUR', 'GBP'];

// Kept outside the view, so that the same wallet is open after the language has been switched.
let selectedId = null;

export function walletsView() {
  let panel = null;

  const picker = walletPicker(select);
  const place = h('div', {});
  const notifications = notificationPanel();
  const live = autoRefresh(load, show);

  async function load() {
    const wallets = await api.wallets();
    const wallet = wallets.find(({ id }) => id === selectedId) ?? wallets[0] ?? null;
    return { wallets, wallet, statement: wallet && await api.statement(wallet.id) };
  }

  function show({ wallets, wallet, statement }) {
    selectedId = wallet?.id ?? null;
    picker.show(wallets, selectedId);
    if (wallet === null) return;

    if (panel?.walletId !== wallet.id) {
      panel = walletPanel(wallet, { onMoneyMoved: live.refresh, notifications: notifications.element });
      place.replaceChildren(panel.element);
    }
    panel.show(wallet, statement);
  }

  function select(walletId) {
    selectedId = walletId;
    return live.refresh();
  }

  function stop() {
    live.stop();
    notifications.stop();
  }

  live.refresh();
  return { title: t('wallets.title'), element: page(live.notice, picker.element, place), stop };
}

/** The wallets as index tabs, and the form that opens another one. */
function walletPicker(onSelect) {
  const welcome = h('div', { hidden: true }, h('h1', {}, t('wallets.first')), h('p', {}, t('wallets.firstHint')));

  const tabs = h('div', { class: 'wallet-tabs' });
  const showTabs = keyedList(tabs, ({ id }) => id, ({ id, currency, balance }) =>
    h('button', { class: 'wallet-tab', type: 'button', 'data-testid': 'wallet-tab', 'data-wallet-id': id, onclick: () => onSelect(id) },
      h('span', {}, currency), ' ', h('span', { class: 'figure' }, formatAmount(balance))));

  const currencies = h('select', { id: 'open-currency', name: 'currency', 'data-testid': 'open-currency' });
  const showCurrencies = keyedList(currencies, (currency) => currency, (currency) =>
    h('option', { value: currency }, `${t(`currency.${currency}`)} (${currency})`));

  const form = h('form', { class: 'open-wallet', hidden: true },
    h('label', { for: 'open-currency' }, t('wallets.new')),
    currencies,
    h('button', { class: 'button is-quiet', 'data-testid': 'open-submit' }, t('wallets.open')),
    formMessage('open-message'));
  onSubmit(form, async ({ currency }) => onSelect((await api.openWallet(currency)).id));

  const element = h('div', { class: 'picker' }, welcome, tabs, form);
  return {
    element,
    show(wallets, openId) {
      const available = CURRENCIES.filter((currency) => !wallets.some((wallet) => wallet.currency === currency));
      showCurrencies(available);
      form.hidden = available.length === 0;
      welcome.hidden = wallets.length > 0;
      element.classList.toggle('is-first', wallets.length === 0);

      showTabs(wallets.map(({ id, currency, balance }) => ({ id, currency, balance })));
      for (const tab of tabs.children) tab.setAttribute('aria-pressed', tab.dataset.walletId === openId);
    },
  };
}
