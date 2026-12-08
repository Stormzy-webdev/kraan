# Kraan

**Is the water on in your suburb?**

Kraan means "tap" in Afrikaans. It's a water outage tracker for South African suburbs, run on reports from the people living there. When your taps run dry you tap "No water here", and when the water comes back you tell everyone that too. The map shows which suburbs are dry right now and how long they've been waiting.

I started it because in Johannesburg the water goes off for days at a time and nobody tells you much. You end up scrolling three WhatsApp groups to work out whether it's just your street. I wanted one place that answers that, and that keeps a record afterwards. A suburb that's had 14 outages this year should be able to show it.

Right now it covers about 35 suburbs in Johannesburg and Cape Town and runs on demo data saved in your browser. A real Supabase backend is next.

## Features

- Map of suburbs in Johannesburg and Cape Town, coloured by status (no water, low pressure, back on) and sized by how long the outage has run
- **Dry gauge**: a depth-scale strip, like the markings on a dam wall, that fills from the top as an outage goes on (6 hours, 1 day, 3 days, 7 days, 7+ days)
- One-tap reporting: "No water here", "Low pressure", "Water's back"
- Outage status worked out from community reports: start time, latest report, number of reports
- Spam protection: one report per suburb per device every 30 minutes
- Watchlist that keeps your suburbs at the top of the list
- Shareable link per suburb
- Responsive (map above the list on phones), keyboard accessible (focus follows you into and out of a suburb), respects reduced motion

## Stack

- React 19 + Vite
- Leaflet / react-leaflet with CARTO light basemap tiles
- Overpass (bundled through Fontsource), based on highway signage lettering
- Plain CSS with design tokens (`src/index.css`)

## Run it

```bash
npm install
npm run dev
npm test      # unit tests for the status and formatting logic (Vitest)
```

### Map tiles

The map uses CARTO's light basemap, which needs a free key (non-commercial: 5 million tiles a month). Request one at [carto.com/basemaps/apikey](https://carto.com/basemaps/apikey), then copy `.env.example` to `.env.local` and set `VITE_CARTO_KEY`. On Vercel, add the same variable under Project Settings → Environment Variables. Without a key the map falls back to greyed-out OpenStreetMap tiles.

### Links

Each suburb has its own link, e.g. `/?suburb=kensington`. Opening it goes straight to that suburb's details, and the browser's back button returns to the list.

## Project structure

```
src/
  data/        suburbs + demo seed reports
  lib/
    store.js   data layer (localStorage for now; swap for a backend here)
    status.js  turns raw reports into a suburb's current state + gauge level (tested)
    format.js  durations and dates (tested)
    tiles.js   which map tiles to use (CARTO with a key, OpenStreetMap without)
  hooks/       useReports (live data), useNow (ticking clock), useWatchlist,
               useSelectedSuburb (open suburb, kept in the URL)
  components/  Header, MapView, SuburbList, SuburbRow, SuburbDetail, DryGauge
```

`store.js` is the only file that knows where data lives. Every function is async and returns the same shapes a real API would, so moving to a backend doesn't touch the UI.

## Roadmap

- [ ] Real backend (Supabase: `reports` table, row-level security, realtime subscriptions)
- [ ] Cape Town official service alerts, shown separately from resident reports
- [ ] Outage history per suburb (outages this year, days without water), shareable
- [ ] Push notifications when a watched suburb goes dry or comes back
- [ ] Johannesburg Water daily notices
- [ ] Water tanker reports
- [ ] More suburbs and metros, "near me", PWA + offline shell for low-data use

## Note

Reports come from residents and aren't official. This build runs on demo data stored in your browser. Use "Reset demo data" in the footer to restore it.

## How it's built

Built with [Claude Code](https://claude.com/claude-code) as a pair programmer. I set the product direction, design rules and architecture (see [CLAUDE.md](CLAUDE.md)), and I review every change.

## Licence

Copyright (c) 2026 Storm Ismail. All rights reserved. The code is public so you can read it, but you may not copy, modify or use it without my written permission. See [LICENSE](LICENSE).
