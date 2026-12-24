const STORAGE_KEY = 'mizan.language';

/** Every language that the interface speaks, and the locale that its numbers and dates follow. */
export const LANGUAGES = { tr: 'tr-TR', en: 'en-GB' };

/** The language of the interface. Turkish, until the user chooses another one. */
class Language extends EventTarget {
  current = localStorage.getItem(STORAGE_KEY) in LANGUAGES ? localStorage.getItem(STORAGE_KEY) : 'tr';
  #texts = {};

  async load() {
    this.#texts = await (await fetch(`/i18n/${this.current}.json`)).json();
    document.documentElement.lang = this.current;
  }

  async switchTo(language) {
    localStorage.setItem(STORAGE_KEY, language);
    this.current = language;
    await this.load();
    this.dispatchEvent(new Event('change'));
  }

  find(key) {
    return this.#texts[key];
  }
}

export const language = new Language();

/** The text for a key, with its {placeholders} filled in. A test makes sure that no key is missing. */
export const t = (key, values = {}) =>
  (language.find(key) ?? key).replace(/\{(\w+)\}/g, (_, name) => values[name]);

/** What to tell the user about an error. A code that has no text yet falls back to what the server said. */
export const explain = ({ code, message }) => language.find(`error.${code}`) ?? message ?? t('error.Unexpected');
