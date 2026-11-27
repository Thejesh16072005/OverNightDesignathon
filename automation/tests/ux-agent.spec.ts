import { test, expect } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { mkdir, writeFile } from 'node:fs/promises';

const personas = [
  { name: 'Alex', profile: 'low vision keyboard user', retries: 1 },
  { name: 'Sam', profile: 'neurodivergent user', retries: 1 },
  { name: 'Priya', profile: 'new-to-digital non-native English user', retries: 1 }
];

for (const persona of personas) {
  test.describe.configure({ retries: persona.retries });

  test(`${persona.name} completes purchase journey`, async ({ page }, testInfo) => {
    await mkdir('artifacts', { recursive: true });
    const started = Date.now();
    const timeline: Array<Record<string, unknown>> = [];
    const consoleErrors: string[] = [];
    const networkFailures: string[] = [];

    page.on('console', message => {
      if (message.type() === 'error') consoleErrors.push(message.text());
    });
    page.on('requestfailed', request => networkFailures.push(`${request.method()} ${request.url()}: ${request.failure()?.errorText}`));

    const record = async (type: string, detail: string) => {
      timeline.push({ persona: persona.name, type, detail, offsetMs: Date.now() - started, timestamp: new Date().toISOString() });
    };

    await page.goto('/');
    await record('Navigate', 'Opened the DemoShop storefront');
    await page.screenshot({ path: `artifacts/${persona.name}-01-home.png`, fullPage: true });

    await page.getByRole('button', { name: 'Add to bag' }).first().click();
    await record('Click', 'Added Nimbus Runner to bag');
    await expect(page.getByText('Bag', { exact: false }).first()).toBeVisible();
    await page.screenshot({ path: `artifacts/${persona.name}-02-bag.png`, fullPage: true });

    await page.getByRole('button', { name: 'Review checkout' }).click();
    await record('Navigate', 'Opened checkout journey');

    await page.getByLabel('Email address').fill('synthesized@example.com');
    await record('Input', 'Entered synthetic masked email');
    await page.getByLabel('Delivery address').fill('100 Synthetic Avenue');
    await record('Input', 'Entered synthetic masked address');

    await page.getByRole('button', { name: /Place order/ }).click();
    await record('Submit', 'Submitted checkout');
    await expect(page.getByText('Order confirmed')).toBeVisible();
    await record('Success', 'Journey completed');

    await page.screenshot({ path: `artifacts/${persona.name}-03-success.png`, fullPage: true });
    await writeFile(`artifacts/${persona.name}-dom.html`, await page.content());
    await writeFile(`artifacts/${persona.name}-timeline.json`, JSON.stringify({ persona: persona.profile, timeline, consoleErrors, networkFailures }, null, 2));

    testInfo.attachments.push({ name: `${persona.name}-timeline`, body: Buffer.from(JSON.stringify(timeline)), contentType: 'application/json' });
  });

  test(`${persona.name} accessibility scan`, async ({ page }) => {
    await mkdir('artifacts', { recursive: true });
    await page.goto('/');

    const results = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
      .analyze();

    const evidence = {
      persona: persona.profile,
      timestamp: new Date().toISOString(),
      url: page.url(),
      violationCount: results.violations.length,
      violations: results.violations.map(violation => ({
        id: violation.id,
        impact: violation.impact,
        help: violation.help,
        helpUrl: violation.helpUrl,
        nodes: violation.nodes.map(node => ({ html: node.html, target: node.target, failureSummary: node.failureSummary }))
      }))
    };

    await writeFile(`artifacts/${persona.name}-axe.json`, JSON.stringify(evidence, null, 2));
    await page.screenshot({ path: `artifacts/${persona.name}-axe.png`, fullPage: true });
    console.log(JSON.stringify(evidence, null, 2));
  });
}

test('Priya completes product discovery journey', async ({ page }) => {
  await mkdir('artifacts', { recursive: true });
  const started = Date.now();
  const timeline: Array<Record<string, unknown>> = [];
  await page.goto('/');
  timeline.push({ persona: 'Priya', type: 'Navigate', detail: 'Opened storefront', offsetMs: Date.now() - started });
  await page.getByLabel('Search products').fill('Nimbus');
  timeline.push({ persona: 'Priya', type: 'Input', detail: 'Searched for Nimbus running shoe', offsetMs: Date.now() - started });
  await expect(page.getByRole('heading', { name: 'Nimbus Runner' })).toBeVisible();
  await page.screenshot({ path: 'artifacts/Priya-01-search.png', fullPage: true });
  await page.getByRole('button', { name: 'Add to bag' }).first().click();
  timeline.push({ persona: 'Priya', type: 'Success', detail: 'Found and added the requested product', offsetMs: Date.now() - started });
  await writeFile('artifacts/Priya-timeline.json', JSON.stringify({ persona: 'new-to-digital non-native English user', timeline, consoleErrors: [], networkFailures: [] }, null, 2));
});
