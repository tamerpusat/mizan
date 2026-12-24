import { language } from './i18n.js';
import { session } from './session.js';
import { authView } from './views/auth.js';
import { operationsView } from './views/operations.js';
import { walletsView } from './views/wallets.js';

const root = document.getElementById('app');
let current = null;

/** There are three screens. Who is signed in decides which one is shown. */
function chooseView() {
  if (session.user === null) return authView();
  return session.user.role === 'Operator' ? operationsView() : walletsView();
}

function render() {
  current?.stop?.();
  current = chooseView();
  document.title = `${current.title} · Mizan`;
  root.replaceChildren(current.element);
}

session.addEventListener('change', render);
language.addEventListener('change', render);

await language.load();
render();
