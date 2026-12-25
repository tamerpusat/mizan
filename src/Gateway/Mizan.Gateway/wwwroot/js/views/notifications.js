import { api } from '../api.js';
import { h, keyedList } from '../dom.js';
import { formatMoment, formatMoney } from '../format.js';
import { t } from '../i18n.js';
import { autoRefresh } from '../refresh.js';

/**
 * What has happened lately. It comes from a service of its own and is loaded on its own. So nobody has to wait for
 * it, and when that service is away, everything else on the screen goes on.
 */
export function notificationPanel() {
  const list = h('ul', { class: 'notifications' });
  const showItems = keyedList(list, ({ id }) => id, notificationItem);
  const empty = h('p', { class: 'hint', hidden: true }, t('notifications.empty'));

  const live = autoRefresh(api.notifications, (items) => {
    showItems(items);
    empty.hidden = items.length > 0;
  }, t('notifications.unavailable'));
  live.notice.dataset.testid = 'notifications-notice';
  live.refresh();

  return {
    element: h('section', {}, h('h2', {}, t('notifications.title')), live.notice, empty, list),
    stop: live.stop,
  };
}

function notificationItem({ kind, amount, currency, counterparty, reason, createdAt }) {
  const values = { amount: formatMoney(amount, currency), currency, counterparty, reason: reason && t(`reason.${reason}`) };
  return h('li', { 'data-testid': 'notification' },
    h('span', {}, t(`notification.${kind}`, values)),
    h('time', { datetime: createdAt }, formatMoment(createdAt)));
}
