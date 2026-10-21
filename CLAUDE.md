# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A Vietnamese wedding invitation site for ~300 expected guests, on **.NET 10 / ASP.NET Core MVC**.
Self-hosted on an Ubuntu server behind a Cloudflare Tunnel, backed by MSSQL. Short-lived —
used in the lead-up to the wedding and discarded after.

Two public faces, one project:

- `congngan.ductoan.dev/wedding` — the general invitation. Shows only wedding-level facts:
  the ceremony (Lễ Thành Hôn) time, date and venue. **No per-guest information.**
- `congngan.ductoan.dev/wedding/invitation/{customerId}` — a guest's personalised card.
  Adds their name and salutation, their own party time and venue, table number and seats.

`/wedding` is a path base stripped by the app itself (`app.UsePathBase`), not by a proxy.
There is no nginx: cloudflared points straight at Kestrel on `127.0.0.1:8080`.

## Commands

```bash
docker compose -f infra/docker-compose.dev.yml up -d --wait   # local MSSQL on 127.0.0.1:14330
dotnet ef database update --project src/WedInvite.Web         # apply migrations
dotnet run --project src/WedInvite.Web                        # http://localhost:8080/wedding
dotnet watch --project src/WedInvite.Web                      # with hot reload
dotnet build                                                  # analyzers are warnings-clean; keep it that way
```

`appsettings.Development.json` is git-ignored (it holds a local password), so a fresh
clone has to create it before the app will start:

```json
{
  "ConnectionStrings": {
    "Wedding": "Server=127.0.0.1,14330;Database=Wedding;User Id=sa;Password=Local_Dev_P4ssw0rd!;TrustServerCertificate=True;Encrypt=False"
  },
  "Admin": { "Key": "dev-admin-key" }
}
```

Without it the app fails at the startup migration, because `appsettings.json` ships an
empty connection string on purpose.

Maintenance runs through the app, not through side scripts:

```bash
dotnet run --project src/WedInvite.Web -- migrate
dotnet run --project src/WedInvite.Web -- list-guests
dotnet run --project src/WedInvite.Web -- add-guest "Hùng Phan" \
    --salutation Anh --slug anh-hung --venue Bride --at 2026-11-21T16:00 --seats 2
```

Guests are normally managed through the CRUD UI at `/wedding/guests`. The admin key
(`tn2026`, hard-coded in `AdminKeyFilter`) is asked once per device via a browser prompt
and kept in the `wedding_admin` cookie. The UI
also offers a **pre-formatted Excel template** (`Tải template Excel`) and **CSV import**.
The template's `Guests` sheet has dropdowns for `salutation`, `venue` and `invited_at`,
sourced from a `Lookup` sheet built from `WeddingOptions` — that is why `invited_at` values
stay parseable. Import **upserts by `slug`**: a slug that exists updates that guest, a blank
one creates a new guest with a generated slug. `guests.csv` export and CSV import share the
same columns, so export → edit → import round-trips.

## Architecture

**One MVC project.** `src/WedInvite.Web`. Controllers stay thin; all data access lives in
`Services/` behind interfaces (`IInvitationService`, `IAdminService`, `IGuestAdminService`).
EF Core configuration is in `Data/Configurations/` via `IEntityTypeConfiguration<T>`.

**No JSON API and no client-side data layer.** The wish wall and its count are server-rendered
into the page. The two forms post to MVC actions and get **HTML fragments** back, which the
client swaps in. They post via `fetch` rather than as plain form posts for one reason: a full
page reload would re-show the envelope gate and stop the music mid-page.

**No sample data.** The wish wall ships empty and shows a "hãy là người đầu tiên" empty state
until a real guest posts. There is deliberately no seeder.

**Three data tables plus a key ring.** `Guests`, `Rsvps`, `Wishes`, and `DataProtectionKeys`.
`Rsvps` has a *filtered* unique index on `GuestId`, so one response per guest (the service
upserts) while anonymous responses from the general invitation accumulate freely.

**Config, not constants.** Everything wedding-specific is in `appsettings.json` under
`Wedding` and bound to `WeddingOptions`: names, parents, both venues, `CeremonyAt`,
`CeremonyVenue`, bank/QR details, the quiz answer, and the salutation suggestion list.
The countdown, the mini calendar and the event card all derive from `CeremonyAt`, so they
cannot drift apart the way the old hardcoded values did.

**The invitation is a slide deck, not a scrolling page.** `<main>` holds `.deck` (fixed,
`overflow:hidden`) wrapping `.deck__track`, which is translated by whole viewport heights.
`deck` in `app.js` owns it: one wheel notch, one swipe or one arrow key moves exactly one
slide. Slides are numbered `data-slide="1..16"` (15 without the personalised slide) and the
counter reads its total from the DOM, never a constant.

Two rules keep it usable and are easy to break:

- **A slide taller than the viewport scrolls its own content first.** `deck.canScrollInner()`
  checks the active `.slide__inner` and only advances at the edge. Without it the RSVP form
  and the wish wall are unreachable. Those two slides are *expected* to overflow; every
  other slide is tuned to fit at 390x844 and up (verified by measuring `scrollHeight`
  against `clientHeight` in a real browser).
- **Every slide's content lives in one `.slide__content` column**, which `.slide__inner`
  centres as a single flex item. Do not go back to auto side margins on each child: any
  base rule using a `margin` shorthand sets the sides to 0 and pins that element left,
  which is invisible on a phone (the column is already full width) and obvious on a
  desktop. That was the cause of the countdown, album caption and thank-you text all
  drifting off-centre on PC only.
- **The 768px and 1024px media queries are the old flat two-column layout.** They widen
  sections and turn the countdown into a band; the deck neutralises them under
  `.slide__inner`. Check both when touching desktop styles.

**Form fields declare `width: 100%; min-width: 0`.** An `<input>` with no width uses a
~20-character intrinsic size; at the body-copy size set by the "BODY-COPY SIZE BUMP" block
that is wider than a phone, and a flex item's default `min-width: auto` propagated it up and
made the whole slide column wider than the viewport.

**Checking mobile layout: headless Edge clamps the viewport to ~492px**, so
`--window-size=414,896` silently measures at 492 and hides exactly the narrow-width bugs
you are looking for. Measure inside an `<iframe>` of the wanted width instead.

Slides carry `data-slide-kind="text|media"`: text slides get a larger type scale, because
without a photo they otherwise look empty. Photo panels are capped in `dvh` (not `vh`, which
is wrong on mobile) with tighter caps under `@media (max-height: 820px)`.

**Frontend is the original hand-written HTML/CSS/JS, preserved.** `wwwroot/app.js` keeps the
envelope gate, audio, countdown, calendar, petal rain, cursor trail, the runaway "No" radio
and the floating wish toast. It owns the DOM outright after first paint — this is the reason
the project is MVC and not Blazor, whose diffing would fight every one of those.

## Conventions specific to this project

- **All visitor-facing copy is Vietnamese**, diacritics included — validation messages on the
  form models too. Log messages and CSV headers stay English.
- **Asset URLs in `style.css` are relative** (`url("assets/hero.webp")`, no leading slash) so
  they resolve under the `/wedding` path base. Do not "fix" them back to absolute.
  In views, use `~/` paths so `Url.Content` applies the path base.
- **CSV import validates a whole row before touching the DbContext.** Mutating the entity
  first meant a row reported as failed was still saved with partial values. Keep the
  parse-then-assign order in `GuestImportService.ApplyRow`.
- **CSV import detects the delimiter** (`,` `;` tab) because Excel on a Vietnamese Windows
  writes `;`, and it rejects non-UTF-8 files with a Vietnamese error rather than importing
  mojibake.
- **The CSV export writes a UTF-8 BOM** (`CsvWriter`) so Excel on a Vietnamese Windows machine
  opens names without mojibake. Don't strip it.
- **`WebEncoderOptions` allows the Latin ranges** so Vietnamese renders literally instead of as
  numeric entities. Emoji still escape; that is fine.
- **Ad-hoc `sqlcmd` DML against `Rsvps` needs `SET QUOTED_IDENTIFIER ON`** — the filtered unique
  index requires it. EF sets it automatically; `sqlcmd` does not.
- **Never add `UseHttpsRedirection` or HSTS.** Cloudflare terminates TLS; Kestrel serves plain
  HTTP on the loopback, so redirecting loops.
- **`UsePathBase` must stay first in the pipeline and `UseRouting` must be explicit.** Without
  that ordering, routing sees the raw path and every POST 405s while GETs still work.
- **`UseForwardedHeaders` must precede `UseRateLimiter`.** Otherwise every visitor looks like
  cloudflared on `127.0.0.1` and they all share one rate-limit bucket.
- **Data Protection keys live in MSSQL**, not on disk — the systemd unit runs
  `ProtectSystem=strict` with no writable paths, and an in-memory key ring would invalidate
  every antiforgery token on restart.
- **A guest has two names and two messages.** `DisplayName` / `PersonalMessage` are the
  primaries and are what the cover (gate) always shows. `DisplayName2` / `PersonalMessage2`
  are optional and are what the inside pages show, via `Guest.DetailAddress` and
  `Guest.DetailMessage`, which fall back to the primaries when empty. `DisplayName2` is
  rendered **verbatim, without the salutation** — it is written as a complete form of
  address; the fallback is `Salutation + DisplayName`. Use the Detail properties inside
  `<main>` and the primaries on the gate.
- **`Guest.InvitedSeats` is nullable with a store default of 0**, and is deliberately not
  shown on the invitation — it exists for the couple's own planning. A blank cell on
  import therefore lands as 0 (the database default applies on insert), while clearing the
  field in the CRUD form writes NULL (an update sends the value). Admin lists render "—"
  for NULL.
- **Guest slugs are opaque** (`SlugGenerator`, 8 chars from a 27-symbol vowel-free alphabet),
  never the primary key: sequential ids would let anyone enumerate the guest list and table
  assignments.
- **Static assets are user-supplied.** `wwwroot/assets/` holds the couple's own photos; the
  paths referenced from `style.css` and the views are slots. Don't generate placeholders.

## Files of note

- `src/WedInvite.Web/Program.cs` — pipeline order, routes, health endpoint.
- `src/WedInvite.Web/Infrastructure/ServiceCollectionExtensions.cs` — all DI registration.
- `src/WedInvite.Web/Views/Invitation/Index.cshtml` — the whole invitation, top to bottom.
- `src/WedInvite.Web/Options/WeddingOptions.cs` — the re-skinning surface.
- `deploy/wedding.service`, `deploy/cloudflared-ingress.yml` — production templates.
- `infra/docker-compose.dev.yml` — local MSSQL only; the root compose file is deployment.
- `deploy/Jenkinsfile` — reference pipeline (explicit migrate + health check). The live
  Jenkins job uses its own inline script; see below.

## Deployment reality (server `hn`)

- **Live at `https://congngan.ductoan.dev/wedding`.** `wedding.ductoan.dev` has no DNS record.
- Everything runs as containers on one host: `wedinvite` (this app, `127.0.0.1:9999->8080`),
  `mssql`, `jenkins` (`:11000`), `keycloak`, `dbgate`.
- The app joins the external `ductoan19_network` and reaches the database as host name
  `mssql`, so no port needs publishing for it.
- **Secrets live at `/var/jenkins_home/wedinvite.env`** inside the Jenkins volume, holding
  `Admin__Key` and `ConnectionStrings__Wedding`. Compose reads it via `env_file`. It is
  deliberately outside the workspace: Jenkins re-clones into
  `/var/jenkins_home/workspace/wedding-invitation`, so a `.env` there would be wiped.
- Database `Wedding`, login `wedding_app` (db_owner on that database only, not `sa`).
- **Migrations run at app startup**, so the Jenkins job needs no migrate step and
  `docker compose up -d --build` is the whole deployment.
- The Jenkins job `wedding-invitation` is triggered by GitHub push and runs
  `docker compose down` then `up -d --build`. That means a few minutes of downtime per
  deploy, because the container is removed before the new image is built. `deploy/Jenkinsfile`
  builds first and only then swaps, if you ever move the job to it.
- **Jenkins auth is Keycloak OIDC**, so its REST API rejects the SSO password — it needs an
  API token. Reading job config and logs via `docker exec jenkins ...` works without auth.
- cloudflared is a **token tunnel**; ingress rules are in the Cloudflare dashboard, not on
  disk, so hostname/port mapping cannot be changed from the server.
