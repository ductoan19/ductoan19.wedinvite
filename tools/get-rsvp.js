// Download the RSVP CSV export and save it locally.
//
//   npm run get:rsvp
//
// Config via env vars (all optional):
//   WEDDING_URL   base URL of the server   (default http://127.0.0.1:8000)
//   ADMIN_KEY     admin key gating export  (default change-me)
//   OUT           output file path         (default rsvp-<YYYYMMDD-HHMMSS>.csv)

const fs = require("fs");

const BASE = (process.env.WEDDING_URL || "http://wedding.ductoan.dev").replace(/\/+$/, "");
const KEY = process.env.ADMIN_KEY || "change-me";

function stamp() {
  const d = new Date();
  const p = (n) => String(n).padStart(2, "0");
  return `${d.getFullYear()}${p(d.getMonth() + 1)}${p(d.getDate())}-${p(d.getHours())}${p(d.getMinutes())}${p(d.getSeconds())}`;
}

const OUT = process.env.OUT || `rsvp-${stamp()}.csv`;
const url = `${BASE}/api/admin/rsvp.csv?key=${encodeURIComponent(KEY)}`;

(async () => {
  try {
    const res = await fetch(url);
    if (!res.ok) {
      const body = await res.text().catch(() => "");
      console.error(`Request failed: ${res.status} ${res.statusText}${body ? ` — ${body}` : ""}`);
      if (res.status === 403) console.error("Wrong ADMIN_KEY — set it, e.g.  ADMIN_KEY=... npm run get:rsvp");
      process.exit(1);
    }
    const buf = Buffer.from(await res.arrayBuffer());
    fs.writeFileSync(OUT, buf);
    console.log(`Saved ${buf.length} bytes → ${OUT}  (from ${BASE})`);
  } catch (err) {
    console.error(`Could not reach ${BASE}: ${err.message}`);
    console.error("Is the server running? Set WEDDING_URL for a remote host.");
    process.exit(1);
  }
})();
