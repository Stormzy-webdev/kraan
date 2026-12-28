# Kraan: project brief for Claude

Kraan ("tap" in Afrikaans) is a community water outage tracker for South African cities. Residents report when their taps run dry, when pressure drops and when water comes back; everyone can see which suburbs are affected and for how long.

How to work on it:
- Explain what you change and why, briefly. The developer reviews every change and must be able to explain every part of the code.
- Prefer small, focused changes that can be committed one at a time, with clear commit messages.
- Keep the code readable for a junior dev: plain JavaScript (no TypeScript yet), comments where the logic isn't obvious, no clever abstractions.

## Hard constraint: everything must stay free

The project runs on free tiers only. Flag any service that costs money before suggesting it. Current choices:
- Frontend hosting: Vercel Hobby
- API: Azure App Service F1 (60 CPU minutes a day, one copy only)
- Database: Azure SQL free offer (100,000 vCore seconds a month). It must be allowed to sleep, so nothing may poll it. Always `AutoPause` when the free amount runs out, never `BillOverUsage`.
- Logs: Application Insights with a daily cap
- Never create or delete anything on Azure without asking first.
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

Frontend: React 19 + Vite, react-leaflet, Overpass font via Fontsource, plain CSS.
API: C#, ASP.NET Core on .NET 10, Entity Framework Core, SQL Server. Bicep and GitHub Actions for Azure.

```
src/
  data/suburbs.js    suburb list with approx coordinates (JHB + Cape Town)
  data/seed.js       demo reports, timed relative to now
  lib/store.js       THE data layer: getReports, addReport, subscribe, getHistory, cooldownRemaining, resetDemo
  lib/apiStore.js    live mode: talks to the C# API (only store.js imports it)
  lib/demoStore.js   demo mode: localStorage (only store.js imports it)
  lib/device.js      this browser's random ID
  lib/status.js      reports -> suburb state (dry | low | restored | unknown), dry gauge maths
  lib/format.js      durations and dates (en-ZA)
  hooks/             useReports (live data), useNow (1-minute tick), useWatchlist (localStorage)
  components/        Header, ConnectionNote, MapView, SuburbList, SuburbRow, SuburbDetail, OutageHistory, DryGauge
api/
  Kraan.Api/         the API
  Kraan.Api.Tests/   xUnit tests; the SQL ones need KRAAN_TEST_SQL and always run in CI
infra/               Bicep files for Azure, see infra/README.md
```

Rules:
- **Only `lib/store.js` knows where data lives.** With `VITE_API_URL` set it uses the API; without it, or with `?demo` in the address, it uses demo data. Never mix the two, and never put demo reports in the real database.
- **The API answers reads from memory** and only touches the database on a cold start or for a new report. `/healthz` never touches it.
- **Privacy:** the database holds a hash of the device ID. The API never sends out anyone else's device ID.
- Report shape: `{ id, suburbId, status: 'no_water' | 'low_pressure' | 'restored', at: <ms timestamp>, deviceId }`. From the API, `deviceId` is null on other people's reports.
- Status logic (lib/status.js): every report since the last "restored" belongs to the current outage; the oldest of them is when it started. Outages with no report for 3 days drop off, and a later report starts a new one; "back on" shows for 24 hours. `OutageHistory.cs` in the API follows the same rules, so change both together.
- Spam limit: one report per suburb per device every 30 minutes, enforced by the API. It also limits by IP address.

- The open suburb lives in the URL (`?suburb=<id>`, `hooks/useSelectedSuburb.js`) so links can be shared.

Run: `npm install`, `npm run dev`, `npm test` (Vitest; `lib/*.test.js`), `npm run build`, `npm run lint`. API: `dotnet test` in `api/`.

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

1. [ ] **C# backend on Azure**: ASP.NET Core API, Azure SQL, checks every 60 seconds. Built and tested; still to be deployed.
2. [ ] **Cape Town official alerts**: GitHub Actions cron fetches the City's public service-alerts feed, stores water outages as "City notice" entries shown separately from resident reports.
3. [ ] **Outage history per suburb**: this year's outages and total time without water are done. Still to do: a shareable page.
4. [ ] **Web Push alerts** for watched suburbs.
5. [ ] **Johannesburg Water notices**: scrape the daily status updates on their website (fragile; isolate the parser).
6. [ ] **Water tanker reports**.
7. [ ] More suburbs and metros, loaded from the database; "near me" via geolocation; PWA/offline shell for low data.

## Deploying

Vercel, connected to the GitHub repo (Stormzy-webdev/kraan). `VITE_API_URL` goes in Vercel's environment variables. The API deploys with the "Deploy API" workflow, started by hand.
