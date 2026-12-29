// Demo mode: made-up reports saved in this browser (localStorage).
// Only store.js imports this file.

import { makeSeedHistory, makeSeedReports } from '../data/seed'
import { getDeviceId } from './device'
import { suburbStatus } from './status'

const REPORTS_KEY = 'kraan.reports.v1'

const listeners = new Set()
let memoryReports = null

function safeRead(key) {
  try {
    return localStorage.getItem(key)
  } catch {
    return null
  }
}

function safeWrite(key, value) {
  try {
    localStorage.setItem(key, value)
  } catch {
    // Private mode or storage full: the app still works for this visit.
  }
}

function loadReports() {
  if (memoryReports) return memoryReports
  const raw = safeRead(REPORTS_KEY)
  try {
    memoryReports = raw ? JSON.parse(raw) : makeSeedReports()
  } catch {
    memoryReports = makeSeedReports()
  }
  return memoryReports
}

function saveReports(reports) {
  memoryReports = reports
  safeWrite(REPORTS_KEY, JSON.stringify(reports))
  listeners.forEach((fn) => fn(reports))
}

export async function getReports() {
  return [...loadReports()].sort((a, b) => a.at - b.at)
}

export const currentReports = getReports

// Demo reports use this device's own clock.
export const clockOffset = () => 0

export async function addReport(suburbId, status) {
  const report = {
    id: crypto.randomUUID(),
    suburbId,
    status,
    at: Date.now(),
    deviceId: getDeviceId(),
  }
  saveReports([...loadReports(), report])
  return report
}

export function subscribe(fn) {
  listeners.add(fn)
  // Keep other open tabs in sync.
  const onStorage = (e) => {
    if (e.key === REPORTS_KEY) {
      memoryReports = null
      fn(loadReports())
    }
  }
  window.addEventListener('storage', onStorage)
  return () => {
    listeners.delete(fn)
    window.removeEventListener('storage', onStorage)
  }
}

export function subscribeConnection(fn) {
  fn({ state: 'demo', loadedAt: Date.now() })
  return () => {}
}

export async function refresh() {}

/**
 * A few made-up past outages plus whatever the demo reports show now, in the
 * same shape the API returns. The real rules live in the API (OutageHistory.cs).
 */
export async function getHistory(suburbId, now = Date.now()) {
  const outages = makeSeedHistory(suburbId, now)
  const reports = (await getReports()).filter((r) => r.suburbId === suburbId)
  const status = suburbStatus(reports, now)

  if (status.state === 'dry' || status.state === 'low') {
    const current = reports.filter((r) => r.at >= status.since)
    // Low pressure on its own isn't an outage.
    if (current.some((r) => r.status === 'no_water')) {
      outages.unshift({
        startedAt: status.since,
        endedAt: null,
        durationMs: now - status.since,
        reportCount: current.length,
        endedBy: null,
      })
    }
  } else if (status.outageMs) {
    const startedAt = status.since - status.outageMs
    const during = reports.filter((r) => r.at >= startedAt && r.at < status.since)
    if (during.some((r) => r.status === 'no_water')) {
      outages.unshift({
        startedAt,
        endedAt: status.since,
        durationMs: status.outageMs,
        reportCount: during.length,
        endedBy: 'restored',
      })
    }
  }

  // Early in January some of these belong to last year, so leave those out.
  const year = new Date(now).getFullYear()
  const yearStart = new Date(year, 0, 1).getTime()
  const thisYear = outages.filter((o) => (o.endedAt ?? now) >= yearStart)
  const totalMs = thisYear.reduce(
    (sum, o) => sum + (o.endedAt ?? now) - Math.max(o.startedAt, yearStart),
    0,
  )
  return { suburbId, year, outageCount: thisYear.length, totalMs, outages: thisYear }
}

/** Put the demo data back. Handy while building. */
export function resetDemo() {
  saveReports(makeSeedReports())
}
