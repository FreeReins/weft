// Every screen passes axe in light, dark and phone layouts (playwright.config.js projects).
import AxeBuilder from '@axe-core/playwright';
import { test, expect, reply } from './fixtures.js';

async function noProblems(page) {
  const results = await new AxeBuilder({ page }).analyze();
  expect(results.violations).toEqual([]);
}

test('setup', async ({ page, api }) => {
  api.set({ 'GET /api/session': { setupRequired: true, user: null } });
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Welcome to Weft' })).toBeVisible();
  await noProblems(page);
});

test('sign-in, with an error', async ({ page, api }) => {
  api.set({
    'GET /api/session': { setupRequired: false, user: null },
    'POST /api/account/sign-in': reply(401, { title: 'Not signed in', detail: "That username and password don't match an account." }),
  });
  await page.goto('/');
  await page.getByLabel('Username').fill('alex');
  await page.getByLabel('Password').fill('wrong password');
  await page.getByRole('button', { name: 'Sign in' }).click();
  await expect(page.getByRole('alert')).toHaveText("That username and password don't match an account.");
  await noProblems(page);
});

test('workspaces', async ({ page, api }) => {
  void api;
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Design team' })).toBeVisible();
  await noProblems(page);
});
