// Moving between setup, sign-in and the app.
import { test, expect, reply } from './fixtures.js';

test('setup signs the first account in and shows its workspaces', async ({ page, api }) => {
  api.set({ 'GET /api/session': { setupRequired: true, user: null } });
  await page.goto('/');
  await page.getByLabel('Username').fill('alex');
  await page.getByLabel('Password').fill('correct horse battery');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByRole('heading', { name: 'Your workspaces' })).toBeVisible();
  await expect(page.getByText('Alex P')).toBeVisible();
});

test('signing out goes back to the sign-in form', async ({ page, api }) => {
  void api;
  await page.goto('/');
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page.getByRole('heading', { name: 'Sign in to Weft' })).toBeVisible();
});

test('a sign-out that fails says so and stays signed in', async ({ page, api }) => {
  api.set({ 'POST /api/account/sign-out': reply(500, { title: 'Server error', detail: 'Weft had a problem.' }) });
  await page.goto('/');
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page.getByRole('alert')).toContainText("You're still signed in");
  await expect(page.getByRole('heading', { name: 'Your workspaces' })).toBeVisible();
});
