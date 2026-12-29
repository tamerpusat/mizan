import { api } from '../api.js';
import { h } from '../dom.js';
import { field, formMessage, onSubmit } from '../forms.js';
import { t } from '../i18n.js';
import { amountCell, columns, languageSwitch, sheet, stamp, wordmark } from '../layout.js';
import { session } from '../session.js';

// Kept outside the view, so that someone who is registering stays there when they switch the language.
let isRegistering = false;

export function authView() {
  const place = h('div', {});

  function show() {
    place.replaceChildren(isRegistering ? registerForm(swap) : signInForm(swap));
  }

  function swap() {
    isRegistering = !isRegistering;
    show();
    place.querySelector('input').focus();
  }

  show();
  return {
    title: t('signIn.title'),
    element: h('main', { class: 'auth' },
      h('div', { class: 'auth-side' },
        languageSwitch(),
        wordmark('is-large'),
        h('p', { class: 'lead' }, t('signIn.lead')),
        session.hasExpired && h('p', { class: 'form-message is-error', role: 'status', 'data-testid': 'session-expired' }, t('signIn.expired')),
        place),
      exampleBooking()),
  };
}

function signIn(user) {
  isRegistering = false;
  session.signIn(user);
}

function signInForm(onSwap) {
  const form = h('form', {},
    h('h1', {}, t('signIn.title')),
    field({ label: t('field.email'), name: 'email', type: 'email', autocomplete: 'email', 'data-testid': 'auth-email' }),
    field({ label: t('field.password'), name: 'password', type: 'password', autocomplete: 'current-password', 'data-testid': 'auth-password' }),
    h('button', { class: 'button', 'data-testid': 'auth-submit' }, t('signIn.submit')),
    formMessage('auth-message'),
    h('p', {}, t('signIn.isNew'), ' ',
      h('button', { class: 'link', type: 'button', 'data-testid': 'auth-switch', onclick: onSwap }, t('signIn.register'))));

  onSubmit(form, async (values) => signIn(await api.login(values)));
  return form;
}

function registerForm(onSwap) {
  const form = h('form', {},
    h('h1', {}, t('register.title')),
    field({ label: t('field.fullName'), name: 'fullName', autocomplete: 'name', 'data-testid': 'auth-name' }),
    field({ label: t('field.email'), name: 'email', type: 'email', autocomplete: 'email', 'data-testid': 'auth-email' }),
    field({ label: t('field.newPassword'), name: 'password', type: 'password', autocomplete: 'new-password', 'data-testid': 'auth-password' }),
    h('button', { class: 'button', 'data-testid': 'auth-submit' }, t('register.submit')),
    formMessage('auth-message'),
    h('p', {}, t('register.isKnown'), ' ',
      h('button', { class: 'link', type: 'button', 'data-testid': 'auth-switch', onclick: onSwap }, t('register.signIn'))));

  onSubmit(form, async (values) => signIn(await api.register(values)));
  return form;
}

/** The idea behind the product, told with three payments: every one of them adds up to zero. */
function exampleBooking() {
  const entries = [
    [t('bank'), t('example.deposit'), -1000],
    ['Ayşe', t('example.deposit'), 1000],
    ['Ayşe', t('example.rent'), -750],
    ['Barış', t('example.rent'), 750],
    ['Barış', t('example.coffee'), -42.5],
    ['Elif', t('example.coffee'), 42.5],
  ];

  return h('section', { class: 'auth-example' },
    h('h2', {}, t('example.title')),
    h('p', {}, t('example.text')),
    h('div', { class: 'printout' },
      sheet(t('example.label'), h('table', {},
        columns(t('column.account'), t('column.purpose'), [t('column.amount'), 'number']),
        h('tbody', {}, entries.map(([account, purpose, amount]) =>
          h('tr', {}, h('td', {}, account), h('td', {}, purpose), amountCell(amount)))),
        h('tfoot', {}, h('tr', {}, h('th', { scope: 'row', colspan: '2' }, t('sum')), amountCell(0))))),
      stamp(true, t('stamp.balanced'))));
}
