// A Playwright `test` whose page has the API answered by stubs, so no Weft or database is needed. Answers come from
// data.js, keyed by "METHOD /path". A test changes one with api.set({ 'GET /api/session': ... }), or makes it fail
// with reply(status, body). A request with no answer fails the test, so add a default here for each new endpoint.
import { test as base, expect } from '@playwright/test';
import * as data from './data.js';

export { expect };

/** An answer that fails with this status and problem details body. */
export function reply(status, body) {
  return { __status: status, body };
}

function defaults() {
  return {
    'GET /api/session': { setupRequired: false, user: data.user },
    'POST /api/setup/account': data.user,
    'POST /api/account/sign-in': data.user,
    'POST /api/account/sign-out': null,
    'GET /api/workspaces': data.workspaces,
  };
}

export const test = base.extend({
  // Automatic, so every test's page has the stubs, even one that never changes an answer.
  api: [async ({ page }, use) => {
    const answers = defaults();
    const unanswered = [];
    await page.route('**/health', (route) => route.fulfill({ json: { status: 'ok' } }));
    await page.route('**/api/live', (route) => route.fulfill({ status: 204 }));
    await page.route('**/api/**', (route) => {
      const url = new URL(route.request().url());
      if (url.pathname === '/api/live') return route.fallback();
      const key = `${route.request().method()} ${url.pathname}`;
      if (!(key in answers)) {
        unanswered.push(key);
        return route.fulfill({ status: 500, json: { title: `No stub for ${key}` } });
      }
      const answer = answers[key];
      if (answer && answer.__status) return route.fulfill({ status: answer.__status, json: answer.body });
      return answer === null ? route.fulfill({ status: 204 }) : route.fulfill({ json: answer });
    });
    await use({ set: (changes) => Object.assign(answers, changes) });
    expect(unanswered, 'requests with no stub in fixtures.js').toEqual([]);
  }, { auto: true }],
});
