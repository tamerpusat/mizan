import { h } from '../dom.js';
import { clearMessages, field, formMessage, onSubmit } from '../forms.js';
import { t } from '../i18n.js';

/**
 * Asks for the reason before something happens that others will want to understand later.
 *
 * @param name        Tells the dialogs of a page apart.
 * @param input       The field for the reason: its label, and the name that the server has for it.
 */
export function reasonDialog(name, { title, input, submit }) {
  let action = null;

  const question = h('p', {});
  const form = h('form', {},
    h('h2', { id: `${name}-title` }, title),
    question,
    field({ autocomplete: 'off', 'data-testid': `${name}-reason`, ...input }),
    h('div', { class: 'actions' },
      h('button', { class: 'button', 'data-testid': `${name}-submit` }, submit),
      h('button', { class: 'button is-quiet', type: 'button', onclick: () => element.close() }, t('dialog.cancel'))),
    formMessage(`${name}-message`));
  const element = h('dialog', { 'aria-labelledby': `${name}-title`, 'data-testid': `${name}-dialog` }, form);

  onSubmit(form, async (values) => {
    await action(values[input.name]);
    element.close();
  });

  return {
    element,
    /** Says what is going to happen, and does it as soon as there is a reason. */
    open(text, act) {
      action = act;
      question.textContent = text;
      form.reset();
      clearMessages(form);
      element.showModal();
    },
  };
}
