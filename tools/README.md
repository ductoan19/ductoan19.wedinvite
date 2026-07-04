# tools/

Headless-browser utilities for capturing screenshots and smoke-testing the dev server. Both are thin wrappers around [Playwright](https://playwright.dev/).

## One-time setup

```powershell
npm install                        # installs playwright (devDependency)
npx playwright install chromium    # downloads the headless browser (~150 MB)
```

## `screenshot.js` — capture any URL

Used to study reference invitation sites whose content is client-rendered (Next.js / React), since `curl` only returns the empty HTML shell.

```powershell
# mobile + desktop full-page captures of a public URL
npm run shoot -- https://hoanganh-huyentrang.mehappy.info/

# template that requires a tap-to-open envelope first
npm run shoot -- https://hoanganh-huyentrang.mehappy.info/ ./ref-shots --tap "207,600"

# tap a specific element instead of a screen coordinate
npm run shoot -- https://example.com ./shots --tap "button.open"
```

Output: `./shots/` (or your second positional arg) gets `mobile-full.png`, `mobile-00..NN.png`, `desktop-full.png`, `desktop-00..NN.png`.

## `smoke.js` — smoke-test the local dev server

Loads the site, clicks the envelope gate, scrolls the whole page, captures one screenshot per viewport, fails on any unexpected JS error.

```powershell
# Terminal 1
npm start                          # uvicorn on http://127.0.0.1:8000

# Terminal 2
npm run smoke                      # captures to ./smoke-shots/
```

It exits non-zero if any `pageerror` or console-error fires. Static-asset 404s (the empty `static/assets/` dir is by design — see CLAUDE.md) are filtered out and don't fail the run.

## Why these are useful

- **Designing**: when copying a reference layout, `screenshot.js` produces a section-by-section storyboard you can scroll through alongside your own work.
- **Reviewing your own changes**: `smoke.js` gives you a quick visual diff and catches the obvious "did my CSS break something" cases without spinning up a real browser.
- **CI hook (optional)**: wire `smoke.js` into Jenkins after `docker compose up` to fail the deploy if the gate doesn't open or the page throws.
