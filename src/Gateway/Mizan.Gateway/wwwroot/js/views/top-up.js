import { api } from '../api.js';
import { h } from '../dom.js';
import { formatMoney } from '../format.js';
import { t } from '../i18n.js';
import { autoRefresh } from '../refresh.js';

const PAUSE = 1000;

/**
 * Tells customers who come back from the bank whether their money has arrived. The bank says that to the server and not
 * to the browser, so this asks the server until it knows. Until then, the payment stays in the address of the page: whoever
 * reloads the page or switches the language in the meantime still wants to know. After that, nobody has to hear it again.
 */
export function topUpNotice({ onFound, onPaid }) {
  const message = h('p', { class: 'notice', role: 'status', 'data-testid': 'top-up-message', hidden: true });
  const id = new URLSearchParams(location.search).get('topUp');
  if (id === null) return { element: message, stop() {} };

  let isFound = false;
  const live = autoRefresh(load, show, t('app.connectionLost'), PAUSE);

  async function load() {
    try {
      return await api.topUp(id);
    } catch (error) {
      // Somebody else has paid, and was signed in here before.
      if (error.status === 404) return null;
      throw error;
    }
  }

  function show(topUp) {
    if (topUp?.status !== 'Started') {
      live.stop();
      history.replaceState(null, '', location.pathname);
    }
    if (topUp === null) return;

    message.hidden = false;
    message.classList.toggle('is-good', topUp.status === 'Paid');
    message.textContent = textFor(topUp);
    if (!isFound) onFound(topUp.walletId);
    isFound = true;
    if (topUp.status === 'Paid') onPaid();
  }

  live.refresh();
  return { element: h('div', {}, live.notice, message), stop: live.stop };
}

function textFor({ status, amount, currency }) {
  switch (status) {
    case 'Paid': return t('deposit.done', { amount: formatMoney(amount, currency) });
    case 'NotPaid': return t('deposit.isNotPaid');
    default: return t('deposit.isPending');
  }
}
