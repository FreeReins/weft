// Who is signed in, and whether Weft still needs setting up. App.svelte picks the screen from this.
import { api } from './api.js';

export const session = $state({
  /** 'loading', 'setup', 'sign-in' or 'ready'. */
  screen: 'loading',
  /** The signed-in account (UserResponse), or null. */
  user: null,
  /** Set when Weft couldn't be reached on the first load. */
  error: '',
});

/** Asks the server which screen to show. */
export async function loadSession() {
  try {
    const answer = await api('GET', '/api/session');
    session.user = answer.user;
    session.screen = answer.setupRequired ? 'setup' : answer.user ? 'ready' : 'sign-in';
    session.error = '';
  } catch (error) {
    session.error = error.message;
  }
}

export async function createFirstAccount(username, displayName, password) {
  session.user = await api('POST', '/api/setup/account', { username, displayName, password });
  session.screen = 'ready';
}

export async function signIn(username, password) {
  session.user = await api('POST', '/api/account/sign-in', { username, password });
  session.screen = 'ready';
}

export async function signOut() {
  await api('POST', '/api/account/sign-out');
  session.user = null;
  session.screen = 'sign-in';
}
