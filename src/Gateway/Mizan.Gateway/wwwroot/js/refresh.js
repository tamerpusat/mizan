import { ApiError } from './api.js';
import { h } from './dom.js';
import { t } from './i18n.js';

const PAUSE = 4000;

/**
 * Keeps a part of the screen up to date: loads when asked to, and again every few seconds while the tab is
 * visible. If two loads overlap, only the newer one is shown, so a slow old answer cannot replace a
 * fresh one. The notice belongs on the screen, and tells the user when the data may be out of date.
 */
export function autoRefresh(load, show, message = t('app.connectionLost'), pause = PAUSE) {
  const notice = h('p', { class: 'notice', role: 'status', hidden: true }, message);
  let newest = 0;
  let timer;
  let hasStopped = false;

  async function refresh() {
    const current = ++newest;
    const isOutdated = () => hasStopped || current !== newest;
    clearTimeout(timer);
    try {
      const data = await load();
      if (isOutdated()) return;
      notice.hidden = true;
      show(data);
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;
      if (!isOutdated()) notice.hidden = false;
    } finally {
      if (!isOutdated()) timer = setTimeout(refreshIfVisible, pause);
    }
  }

  function refreshIfVisible() {
    if (document.hidden) timer = setTimeout(refreshIfVisible, pause);
    else refresh();
  }

  function stop() {
    hasStopped = true;
    clearTimeout(timer);
  }

  return { notice, refresh, stop };
}
