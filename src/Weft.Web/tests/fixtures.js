// A Playwright `test` whose page has the API answered by stubs, so no Weft or database is needed. Add a route here for
// each new API address a screen loads.
import { test as base } from '@playwright/test';

export { expect } from '@playwright/test';

export const test = base.extend({
  page: async ({ page }, use) => {
    await page.route('**/health', (route) => route.fulfill({ json: { status: 'ok' } }));
    await page.route('**/api/live', (route) => route.fulfill({ status: 204 }));
    await use(page);
  },
});
