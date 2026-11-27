import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

 test('PersonaUX navigation and run controls work in demo mode', async ({ page }) => {
  await page.goto('http://localhost:5173');
  await expect(page.getByRole('heading', { name: 'Experience health' })).toBeVisible();

  await page.getByRole('button', { name: 'New test run' }).click();
  await expect(page.getByRole('heading', { name: 'Start a new UX run' })).toBeVisible();
  await page.getByRole('button', { name: 'Generate & run with AI' }).click();

  await page.getByRole('button', { name: 'Findings' }).click();
  await expect(page.getByRole('heading', { name: 'Prioritized findings' })).toBeVisible();

  await page.getByRole('button', { name: 'Replay' }).click();
  await expect(page.getByRole('heading', { name: 'Journey replay' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Play replay' })).toBeVisible();

  await page.getByRole('button', { name: 'Heatmap' }).click();
  await expect(page.getByRole('heading', { name: 'Journey abandonment heatmap' })).toBeVisible();

  await page.getByRole('button', { name: 'Versions' }).click();
  await expect(page.getByRole('heading', { name: 'Version comparison' })).toBeVisible();

  await page.getByRole('button', { name: 'Reports' }).click();
  await expect(page.getByRole('heading', { name: 'Executive reports' })).toBeVisible();
 });

 test('PersonaUX has no serious or critical Axe violations', async ({ page }) => {
  await page.goto('http://localhost:5173');
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
    .analyze();

  const seriousOrCritical = results.violations.filter(v => v.impact === 'serious' || v.impact === 'critical');
  expect(seriousOrCritical).toEqual([]);
 });

 test('PersonaUX chat agent opens and answers workspace questions', async ({ page }) => {
  await page.goto('http://localhost:5173');
  await page.getByRole('button', { name: 'Open PersonaUX chat agent' }).click();
  await expect(page.getByRole('dialog', { name: 'PersonaUX AI chat agent' })).toBeVisible();
  await page.getByRole('button', { name: 'Top finding' }).click();
  await page.getByRole('button', { name: 'Send message' }).click();
  await expect(page.getByText('You', { exact: true }).last()).toBeVisible();
  await expect(page.getByText(/top finding|checkout|finding/i).last()).toBeVisible({ timeout: 5000 });
 });
