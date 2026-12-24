import { ApiError, newIdempotencyKey } from './api.js';
import { h } from './dom.js';
import { formatAmount, parseAmount } from './format.js';
import { explain, t } from './i18n.js';

let created = 0;

/** A labelled input, with a place for its error that screen readers announce together with it. */
export function field({ label, name, ...attributes }) {
  const id = `field-${++created}`;
  return h('div', { class: 'field' },
    h('label', { for: id }, label),
    h('input', { id, name, 'aria-describedby': `${id}-error`, ...attributes }),
    h('p', { id: `${id}-error`, class: 'field-error', 'data-error-for': name, 'data-testid': `error-${name}`, hidden: true }));
}

export const amountField = (currency, attributes) =>
  field({ label: t('field.amount', { currency }), name: 'amount', inputmode: 'decimal', autocomplete: 'off', placeholder: formatAmount(0), ...attributes });

export const walletNumberField = (attributes) =>
  field({ label: t('field.walletNumber'), name: 'walletNumber', autocomplete: 'off', placeholder: 'MZ00 0000 0000 0000', ...attributes });

/** The message area of a form: a refusal, or the good news. */
export const formMessage = (testId) =>
  h('p', { class: 'form-message', role: 'status', 'data-testid': testId, hidden: true });

/**
 * Runs an action when the form is submitted, one at a time. If it is refused, the reason appears
 * next to the field that the server names, or in the form's message area if it names none.
 */
export function onSubmit(form, action) {
  form.noValidate = true;
  form.addEventListener('click', (event) => {
    // The second half of a double click can arrive so late that the form is already about something else.
    if (event.detail > 1 && event.target.closest('button')) event.preventDefault();
  });
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    if (form.hasAttribute('aria-busy')) return;

    clearMessages(form);
    form.setAttribute('aria-busy', 'true');
    try {
      await action(Object.fromEntries(new FormData(form)), event.submitter);
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;
      showError(form, error);
    } finally {
      form.removeAttribute('aria-busy');
    }
  });
}

/**
 * Like onSubmit, for forms that pay. The key stays the same for as long as the payment does, so that
 * sending it again after a lost connection cannot pay twice. Changing anything makes it a new payment.
 */
export function onPay(form, pay) {
  let key;
  let confirmation;
  const startNewPayment = () => {
    key = newIdempotencyKey();
    confirmation = null;
  };
  form.addEventListener('input', startNewPayment);
  startNewPayment();

  onSubmit(form, async (values) => {
    // Whoever sends an unchanged form after its payment went through has only clicked once too often.
    // Telling them that the amount is missing would look as if the payment had failed.
    const goodNews = confirmation ?? await pay(values, key);
    form.reset();
    form.dispatchEvent(new Event('input'));
    confirmation = goodNews;
    showSuccess(form, confirmation);
  });
}

/** Stops the submission with a message next to a field, just as if the server had refused it. */
export function refuse(fieldName, code) {
  throw new ApiError('Validation.Failed', { errors: { [fieldName]: [{ code }] } });
}

/** Reads an amount, or refuses it. */
export function readAmount(text) {
  return parseAmount(text) ?? refuse('amount', 'Amount.Unreadable');
}

export function showSuccess(form, text) {
  const message = form.querySelector('.form-message');
  message.textContent = text;
  message.classList.remove('is-error');
  message.hidden = false;
}

function showError(form, error) {
  const unplaced = [];
  for (const [name, reasons] of Object.entries(error.fields)) {
    const place = form.querySelector(`[data-error-for="${name}"]`);
    if (place) {
      place.textContent = reasons.map(explain).join(' ');
      place.hidden = false;
      form.elements[name].setAttribute('aria-invalid', 'true');
    } else {
      unplaced.push(...reasons.map(explain));
    }
  }

  const invalid = form.querySelector('[aria-invalid]');
  invalid?.focus();
  if (invalid && unplaced.length === 0) return;

  const message = form.querySelector('.form-message');
  message.textContent = unplaced.length > 0 ? unplaced.join(' ') : error.message;
  message.classList.add('is-error');
  message.hidden = false;
}

export function clearMessages(form) {
  for (const message of form.querySelectorAll('.field-error, .form-message')) message.hidden = true;
  for (const input of form.querySelectorAll('[aria-invalid]')) input.removeAttribute('aria-invalid');
}
