# Kraan: project brief for Claude

Kraan ("tap" in Afrikaans) is a community water outage tracker for South African cities. Residents report when their taps run dry, when pressure drops and when water comes back; everyone can see which suburbs are affected and for how long.

How to work on it:
- Explain what you change and why, briefly. The developer reviews every change and must be able to explain every part of the code.
- Prefer small, focused changes that can be committed one at a time, with clear commit messages.
- Keep the code readable for a junior dev: plain JavaScript (no TypeScript yet), comments where the logic isn't obvious, no clever abstractions.

## Hard constraint: everything must stay free

The project runs on free tiers only. Flag any service that costs money before suggesting it. Current choices:
- Hosting: Vercel Hobby
- Backend (next step): Supabase Free. Free projects pause after a week of low activity; a scheduled job hitting the DB keeps it awake.
- Scheduled jobs: GitHub Actions cron (free on public repos)
- Map tiles: CARTO light basemap. Since Sept 2026 it needs a free key (non-commercial, 5M tiles/month) in `VITE_CARTO_KEY`; without one, `lib/tiles.js` falls back to greyed-out OpenStreetMap tiles.
- Notifications: Web Push (VAPID). No paid push service.
- Avoid: X/Twitter API (paid), WhatsApp Business API (paid per conversation)

## Positioning (why this exists next to ESP)

ESP (EskomSePush) already tracks power, water and internet outages from community reports, and water is now its biggest use. Kraan doesn't try to beat it at "is it off right now". It differs by:
1. **Accountability history**: per-suburb outage records ("14 outages this year, 41 days without water") that residents, WaterCAN-style advocates and ward councillors can share as evidence.
2. **Residents' associations**: an association can set up a tracker for its area quickly.
3. **Water tankers**: residents report where tankers are.
4. **Water only, no chat**: focused and fast.

## Stack and structure

React 19 + Vite, react-leaflet, Overpass font via Fontsource, plain CSS.

```
src/
  data/suburbs.js    suburb list with approx coordinates (JHB + Cape Town)
  data/seed.js       demo reports, timed relative to now
  lib/store.js       THE data layer: getReports, addReport, subscribe, cooldownRemaining, resetDemo
  lib/status.js      reports -> suburb state (dry | low | restored | unknown), dry gauge maths
  lib/format.js      durations and dates (en-ZA)
  hooks/             useReports (live data), useNow (1-minute tick), useWatchlist (localStorage)
  components/        Header, MapView, SuburbList, SuburbRow, SuburbDetail, DryGauge
```

Rules:
- **Only `lib/store.js` knows where data lives.** It currently uses localStorage. When moving to Supabase, rewrite store.js and keep the function signatures and data shapes the same; components shouldn't need to change.
- Report shape: `{ id, suburbId, status: 'no_water' | 'low_pressure' | 'restored', at: <ms timestamp>, deviceId }`.
- Status logic (lib/status.js): every report since the last "restored" belongs to the current outage; the oldest of them is when it started. Outages with no report for 3 days drop off; "back on" shows for 24 hours.
- Spam limit: one report per suburb per device every 30 minutes.

- The open suburb lives in the URL (`?suburb=<id>`, `hooks/useSelectedSuburb.js`) so links can be shared.

Run: `npm install`, `npm run dev`, `npm test` (Vitest; `lib/*.test.js`), `npm run build`, `npm run lint`.

## Design system (keep to it)

Concept: reservoirs and dry taps, not a generic blue "water app".

| Token | Hex | Use |
|---|---|---|
| `--limewash` | #EDEFEA | page background |
| `--paper` | #F7F8F5 | side panel |
| `--ink` | #0F2A33 | text, selected states |
| `--teal` / `--teal-ink` | #137C86 / #0D5E66 | water on / back; teal-ink for small text |
| `--ochre` / `--ochre-ink` | #C98E1F / #7D5307 | no water; ochre-ink for text (ochre itself fails contrast as text) |
| `--silt` | #8FA9A8 | low pressure |
| `--concrete` | #C7CCC5 | borders |
| `--water-pale` | #D3E5E3 | gauge track, map background |

- Type: Overpass only (based on highway signage lettering). Scale is a major third on 16px (`--step--1` to `--step-4` in index.css). Sentence case everywhere; no all-caps labels, no eyebrow labels, no arrows on buttons.
- **The dry gauge is the one bold element**: a depth-scale strip like the markings on a dam wall, filling with ochre from the top as an outage runs (steps: 6h, 1 day, 3 days, 7 days, 7+). Keep everything else quiet. Don't add stat cards, gradients or decorative shadows.
- Layout: list panel left, map right; on phones (≤760px) map on top, list below.
- One page-load animation (gauges filling). Respect `prefers-reduced-motion`. Keep visible keyboard focus and AA contrast.
- Copy: plain, active voice, from the resident's point of view. Buttons say exactly what happens ("No water here", "Watch this suburb"). Errors explain what to do, never apologise.

## Roadmap (in order)

1. [ ] **Supabase backend**: `reports` table, row-level security (anyone can insert, nobody can update or delete), realtime subscription in store.js, anonymous auth or device ID for the cooldown, enforced server-side. Env vars in `.env.local` (never commit keys).
2. [ ] **Cape Town official alerts**: GitHub Actions cron fetches the City's public service-alerts feed, stores water outages as "City notice" entries shown separately from resident reports.
3. [ ] **Outage history per suburb**: past outages, count this year, total days without water, shareable link.
4. [ ] **Web Push alerts** for watched suburbs.
5. [ ] **Johannesburg Water notices**: scrape the daily status updates on their website (fragile; isolate the parser).
6. [ ] **Water tanker reports**.
7. [ ] More suburbs and metros, loaded from the database; "near me" via geolocation; PWA/offline shell for low data.

## Deploying

Vercel, connected to the GitHub repo (Stormzy-webdev/kraan). Supabase keys go in Vercel's environment variables.
