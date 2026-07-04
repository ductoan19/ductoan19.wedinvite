// Capture mobile + desktop screenshots of any URL (full page + scroll-by-viewport).
//
// Usage:
//   node tools/screenshot.js <url> [out-dir]
//   node tools/screenshot.js https://example.com ./shots
//
// Tap-to-open templates: pass --tap "<selector or x,y>" to click before capturing.
//   node tools/screenshot.js https://hoanganh-huyentrang.mehappy.info/ ./ref-shots --tap "207,600"
//
// Mostly used to capture mehappy.info-style reference invitations whose content
// is client-rendered (Next.js), so a plain `curl` only returns the empty HTML shell.

const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const args = process.argv.slice(2);
if (args.length < 1) {
  console.error('usage: node tools/screenshot.js <url> [out-dir] [--tap "selector|x,y"]');
  process.exit(1);
}
const URL = args[0];
const OUT = path.resolve(args[1] && !args[1].startsWith('--') ? args[1] : './shots');
const tapIdx = args.indexOf('--tap');
const TAP = tapIdx >= 0 ? args[tapIdx + 1] : null;

fs.mkdirSync(OUT, { recursive: true });

const MOBILE_VIEWPORT = { width: 414, height: 896 };
const DESKTOP_VIEWPORT = { width: 1280, height: 800 };

async function capture(page, prefix, viewport) {
  const total = await page.evaluate(() => document.body.scrollHeight);
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.waitForTimeout(800);
  await page.screenshot({ path: path.join(OUT, `${prefix}-full.png`), fullPage: true });
  const step = viewport.height - 100;
  let i = 0;
  for (let y = 0; y < total && i < 30; y += step, i++) {
    await page.evaluate((y) => window.scrollTo(0, y), y);
    await page.waitForTimeout(700);
    await page.screenshot({ path: path.join(OUT, `${prefix}-${String(i).padStart(2,'0')}.png`) });
  }
  return i;
}

async function tryTap(page) {
  if (!TAP) return;
  const xy = TAP.match(/^(\d+)\s*,\s*(\d+)$/);
  if (xy) {
    console.log(`tapping at (${xy[1]},${xy[2]})...`);
    await page.touchscreen.tap(parseInt(xy[1], 10), parseInt(xy[2], 10));
  } else {
    console.log(`clicking selector "${TAP}"...`);
    await page.locator(TAP).first().click({ timeout: 3000 }).catch(e => console.error('tap failed:', e.message));
  }
  await page.waitForTimeout(3000);
}

(async () => {
  const browser = await chromium.launch();
  try {
    // Mobile pass
    const mobile = await browser.newContext({
      viewport: MOBILE_VIEWPORT,
      deviceScaleFactor: 2,
      isMobile: true,
      hasTouch: true,
      userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 16_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/16.0 Mobile/15E148 Safari/604.1',
    });
    const mPage = await mobile.newPage();
    console.log(`loading ${URL} (mobile)...`);
    await mPage.goto(URL, { waitUntil: 'networkidle', timeout: 60000 });
    await mPage.waitForTimeout(2000);
    await tryTap(mPage);
    const mCount = await capture(mPage, 'mobile', MOBILE_VIEWPORT);
    console.log(`  → ${mCount} mobile screens`);
    await mobile.close();

    // Desktop pass
    const desktop = await browser.newContext({
      viewport: DESKTOP_VIEWPORT,
      deviceScaleFactor: 1,
    });
    const dPage = await desktop.newPage();
    console.log(`loading ${URL} (desktop)...`);
    await dPage.goto(URL, { waitUntil: 'networkidle', timeout: 60000 });
    await dPage.waitForTimeout(2000);
    await tryTap(dPage);
    const dCount = await capture(dPage, 'desktop', DESKTOP_VIEWPORT);
    console.log(`  → ${dCount} desktop screens`);
    await desktop.close();

    console.log('done →', OUT);
  } finally {
    await browser.close();
  }
})().catch(e => { console.error(e); process.exit(1); });
