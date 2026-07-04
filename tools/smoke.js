// Smoke-test the local dev server: load it, click the envelope, scroll the page,
// dump screenshots, fail on any pageerror / console error.
//
// Usage:
//   node tools/smoke.js                          # uses http://127.0.0.1:8000
//   node tools/smoke.js http://127.0.0.1:8001    # custom URL
//
// Workflow:
//   npm start                       (in another terminal)
//   node tools/smoke.js
//   start ./smoke-shots             (open the captures)

const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const URL = process.argv[2] || 'http://127.0.0.1:8000/';
const OUT = path.resolve('./smoke-shots');
fs.mkdirSync(OUT, { recursive: true });

(async () => {
  const browser = await chromium.launch();
  const ctx = await browser.newContext({
    viewport: { width: 414, height: 896 },
    deviceScaleFactor: 2,
    isMobile: true,
    hasTouch: true,
    userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 16_0 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148 Safari/604.1',
  });
  const page = await ctx.newPage();
  const errors = [];
  page.on('pageerror', e => errors.push('PAGEERROR ' + e.message));
  page.on('console', m => { if (m.type() === 'error') errors.push('CONSOLE ' + m.text()); });

  console.log(`loading ${URL}...`);
  await page.goto(URL, { waitUntil: 'networkidle', timeout: 30000 });
  await page.waitForTimeout(1500);
  await page.screenshot({ path: path.join(OUT, 'a-cover.png') });

  // Open the envelope gate
  const envelope = page.locator('#envelope, #open-btn').first();
  if (await envelope.count() > 0) {
    console.log('opening gate...');
    await envelope.click();
    await page.waitForTimeout(2500);
  }

  // Scroll through the whole page
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.waitForTimeout(500);
  const total = await page.evaluate(() => document.body.scrollHeight);
  console.log('page height:', total);
  const vh = 896;
  let i = 0;
  for (let y = 0; y < total; y += vh - 100) {
    await page.evaluate((y) => window.scrollTo(0, y), y);
    await page.waitForTimeout(700);
    await page.screenshot({ path: path.join(OUT, `b-${String(i).padStart(2,'0')}.png`) });
    i++;
    if (i > 40) break;
  }
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.waitForTimeout(400);
  await page.screenshot({ path: path.join(OUT, 'full.png'), fullPage: true });

  console.log(`captured ${i} screens → ${OUT}`);
  if (errors.length) {
    console.log('--- ERRORS ---');
    for (const e of errors) console.log(e);
  } else {
    console.log('no errors ✓');
  }

  await browser.close();
  // Exit non-zero if we saw any non-asset-404 errors so CI can fail.
  // Static asset 404s (hero.jpg, gallery-*.jpg) are expected — see CLAUDE.md.
  const realErrors = errors.filter(e => !/Failed to load resource.*404/.test(e));
  process.exit(realErrors.length ? 1 : 0);
})().catch(e => { console.error(e); process.exit(1); });
