# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A single-page Vietnamese wedding invitation site for ~300 expected visitors. Self-hosted on an Ubuntu server fronted by nginx + Cloudflare Tunnel. Short-lived — used in the lead-up to the wedding date in `static/index.html` (`#countdown[data-target]`) and discarded after.

The whole app is one FastAPI process that serves the static frontend *and* the JSON API on the same port. There is no build step and no JS framework — `static/` ships as-is.

## Commands

Windows dev (the Python launcher `py` is used because `python`/`python3` are hijacked by the Microsoft Store stub on Windows):

```powershell
npm run setup       # first time only — creates .venv and installs requirements
npm start           # uvicorn with --reload on http://127.0.0.1:8000
npm run start:prod  # binds 0.0.0.0, no reload (used by systemd in production)
npm run open        # opens the browser tab
```

There are no tests, no linter, and no build step. Save a file, the browser reloads via uvicorn `--reload`.

Production runs under systemd via `deploy/wedding.service`, proxied by nginx (`deploy/nginx.conf`). The `ADMIN_KEY` env var gates the CSV export endpoints — set it in the systemd unit, not in code.

## Architecture

**One process, two responsibilities.** `main.py` mounts `static/` at `/` via `StaticFiles(html=True)` *after* declaring `/api/*` routes. Order matters — the static mount is a catch-all and must come last, otherwise it shadows the API.

**Data layer is intentionally tiny.** SQLite at `data/wedding.db`, two tables (`rsvp`, `wishes`), initialized at import time by `init_db()`. Schema lives inline in `main.py` — no migrations, no ORM. The `db()` context manager opens a fresh connection per request; that's fine at this scale.

**Spam defenses, not auth.** There is no user login. Forms are protected by (1) a `website` honeypot field validated to `max_length=0` in the Pydantic models, and (2) nginx `limit_req` on `/api/`. Admin CSV export uses a query-string `key=` matched against `ADMIN_KEY`.

**Frontend is plain HTML/CSS/JS** loaded via CDN libraries (AOS, Swiper, Rellax, tsParticles, canvas-confetti). The `#gate` landing screen exists specifically to satisfy the browser's user-gesture requirement for audio autoplay — its click handler is also where the heavier libraries (Swiper, Rellax, tsParticles) are initialized so they don't block first paint.

**Static assets are user-supplied.** `static/assets/` is empty by design — the placeholder paths in `index.html` (e.g. `hero.jpg`, `gallery-1.jpg`...`gallery-8.jpg`, `story-1.jpg`...`story-5.jpg`, `qr-groom.png`, `qr-bride.png`, `music.mp3`, `map.jpg`) are slots the user fills with their own photos. Don't generate placeholders; leave the slots referenced.

## Conventions specific to this project

- **All user-facing copy is Vietnamese.** When editing HTML or JS strings, keep diacritics correct (UTF-8 everywhere). Error messages returned from the API can be English; messages rendered to visitors must be Vietnamese.
- **Per-couple config lives at the top of `static/app.js`** (`BANK_INFO`, `QUIZ_ANSWER`). The countdown target is in `index.html` on `#countdown[data-target]`. These are the three places to edit when re-skinning for a different wedding.
- **The CSV export uses a UTF-8 BOM** (`﻿`) so Excel opens Vietnamese names without garbling — don't strip it.
- **Pin versions loosely.** `requirements.txt` uses `>=` rather than `==` because exact pins on `pydantic` previously broke on Python 3.14 (no wheels). Keep that flexibility.
- **The `(.venv)` prompt being active while running `npm run setup` will break venv recreation** (Windows file lock on `python.exe`). If the user reports `Unable to copy ... venvlauncher.exe`, they need to `deactivate` first.

## Files of note

- `main.py` — FastAPI app, SQLite schema, all API routes, static mount. Single file by design.
- `static/index.html` — every visible section in one file (~15 sections, top to bottom: hero → countdown → story → couple → timeline → gallery → events → schedule → dresscode → gift/QR → RSVP → wishes → FAQ → quiz → thanks).
- `static/app.js` — boots AOS on DOMContentLoaded; boots Swiper/Rellax/tsParticles only after the gate is clicked.
- `deploy/wedding.service`, `deploy/nginx.conf` — production deployment templates with hardening + rate limiting.
