const STORAGE_KEY = 'mizan.user';

/** Who is signed in. Kept per tab, so that two tabs can be two different customers. */
class Session extends EventTarget {
  user = JSON.parse(sessionStorage.getItem(STORAGE_KEY));
  hasExpired = false;

  signIn(user) {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(user));
    this.#change(user, false);
  }

  signOut() {
    sessionStorage.removeItem(STORAGE_KEY);
    this.#change(null, false);
  }

  expire() {
    sessionStorage.removeItem(STORAGE_KEY);
    this.#change(null, true);
  }

  #change(user, hasExpired) {
    this.user = user;
    this.hasExpired = hasExpired;
    this.dispatchEvent(new Event('change'));
  }
}

export const session = new Session();
