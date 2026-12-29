// Works out each suburb's current state from its reports.
//
// The idea: walk back from the newest report. Every report since the last
// "water's back" counts towards the current outage, and the oldest of those
// is when the outage started. If nobody reports for 3 days, that outage is
// over, and a later report starts a new one. The API's outage history
// (api/Kraan.Api/OutageHistory.cs) follows the same rules.

const HOUR = 60 * 60 * 1000
const DAY = 24 * HOUR

// After this long with no new reports, a suburb drops off the map.
const OUTAGE_STALE_AFTER = 3 * DAY
const RESTORED_SHOWN_FOR = DAY

/** Index of the first report in the outage that reports[end] belongs to. */
function outageStartIndex(reports, end) {
  let i = end
  while (
    i > 0 &&
    reports[i - 1].status !== 'restored' &&
    reports[i].at - reports[i - 1].at <= OUTAGE_STALE_AFTER
  )
    i--
  return i
}

/**
 * @returns {{ state: 'dry'|'low'|'restored'|'unknown', since?: number,
 *             lastAt?: number, confirmations?: number, outageMs?: number }}
 */
export function suburbStatus(reports, now = Date.now()) {
  if (!reports.length) return { state: 'unknown' }
  const last = reports[reports.length - 1]

  if (last.status === 'restored') {
    if (now - last.at > RESTORED_SHOWN_FOR) return { state: 'unknown' }
    // How long did the outage before this last?
    let i = reports.length - 1
    while (i >= 0 && reports[i].status === 'restored') i--
    const firstRestored = reports[i + 1]
    // If the last report was over 3 days earlier, we don't know when it ended.
    const known = i >= 0 && firstRestored.at - reports[i].at <= OUTAGE_STALE_AFTER
    return {
      state: 'restored',
      since: firstRestored.at,
      lastAt: last.at,
      confirmations: reports.length - 1 - i,
      outageMs: known ? firstRestored.at - reports[outageStartIndex(reports, i)].at : undefined,
    }
  }

  if (now - last.at > OUTAGE_STALE_AFTER) return { state: 'unknown' }

  const streak = reports.slice(outageStartIndex(reports, reports.length - 1))
  return {
    state: last.status === 'low_pressure' ? 'low' : 'dry',
    since: streak[0].at,
    lastAt: last.at,
    confirmations: streak.length,
  }
}

/** Group reports by suburb and work out every suburb's state. */
export function allStatuses(reports, suburbs, now = Date.now()) {
  const bySuburb = {}
  for (const r of reports) (bySuburb[r.suburbId] ||= []).push(r)
  const out = {}
  for (const s of suburbs) {
    const list = bySuburb[s.id] || []
    out[s.id] = { ...suburbStatus(list, now), reports: list }
  }
  return out
}

// Dry gauge steps: under 6 hours, under a day, under 3 days, under a week, a week or more.
export const GAUGE_STEPS = [
  { upTo: 6 * HOUR, label: '6h' },
  { upTo: DAY, label: '1 day' },
  { upTo: 3 * DAY, label: '3 days' },
  { upTo: 7 * DAY, label: '7 days' },
  { upTo: Infinity, label: '7+ days' },
]

/** 0–1, how full the dry gauge is. Each step fills an equal share. */
export function gaugeLevel(ms) {
  if (!ms || ms <= 0) return 0
  let prev = 0
  for (let i = 0; i < GAUGE_STEPS.length; i++) {
    const { upTo } = GAUGE_STEPS[i]
    if (ms < upTo) {
      const within = upTo === Infinity ? 1 : (ms - prev) / (upTo - prev)
      return (i + within) / GAUGE_STEPS.length
    }
    prev = upTo
  }
  return 1
}

/** 0–4, which step the outage is in. Used for marker size. */
export function gaugeStep(ms) {
  return GAUGE_STEPS.findIndex((s) => ms < s.upTo)
}
