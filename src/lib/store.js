// The data layer. Every part of the UI goes through these functions,
// so swapping localStorage for a real backend (Supabase, Express + Postgres)
// later only means rewriting this file. The function signatures stay the same.

import { makeSeedReports } from '../data/seed'

const REPORTS_KEY = 'kraan.reports.v1'
const DEVICE_KEY = 'kraan.device'

// One report per suburb per device every 30 minutes, to stop spam taps.
export const REPORT_COOLDOWN_MS = 30 * 60 * 1000

const listeners = new Set()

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

let memoryReports = null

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

export function getDeviceId() {
  let id = safeRead(DEVICE_KEY)
  if (!id) {
    id = crypto.randomUUID()
    safeWrite(DEVICE_KEY, id)
  }
  return id
}

/** All reports, oldest first. */
export async function getReports() {
  return [...loadReports()].sort((a, b) => a.at - b.at)
}

/** Milliseconds until this device may report on this suburb again (0 = now). */
export function cooldownRemaining(reports, suburbId, now = Date.now()) {
  const me = getDeviceId()
  const mine = reports.filter((r) => r.suburbId === suburbId && r.deviceId === me)
  if (!mine.length) return 0
  const last = Math.max(...mine.map((r) => r.at))
  return Math.max(0, last + REPORT_COOLDOWN_MS - now)
}

/** Add a report. status: 'no_water' | 'low_pressure' | 'restored' */
export async function addReport(suburbId, status) {
  const reports = loadReports()
  const wait = cooldownRemaining(reports, suburbId)
  if (wait > 0) {
    const err = new Error('cooldown')
    err.waitMs = wait
    throw err
  }
  const report = {
    id: crypto.randomUUID(),
    suburbId,
    status,
    at: Date.now(),
    deviceId: getDeviceId(),
  }
  saveReports([...reports, report])
  return report
}

/** Get told whenever reports change. Returns an unsubscribe function. */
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

/** Put the demo data back. Handy while building. */
export function resetDemo() {
  saveReports(makeSeedReports())
}
