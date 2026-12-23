// Every screen passes axe in light, dark and phone layouts (playwright.config.js projects).
import AxeBuilder from '@axe-core/playwright';
import { test, expect } from './fixtures.js';

test('the welcome page has no accessibility problems', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('status')).toHaveText('The server is up.');
  const results = await new AxeBuilder({ page }).analyze();
  expect(results.violations).toEqual([]);
});
