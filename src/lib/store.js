// The data layer. Every part of the UI goes through these functions, and this
// is the only file that knows where the data lives:
//   apiStore.js   the real reports, from the C# API
//   demoStore.js  made-up reports, saved in this browser only
//
// The mode is picked once, when the page loads, so real and demo reports can
// never end up mixed together.

import * as apiStore from './apiStore'
import * as demoStore from './demoStore'
import { getDeviceId } from './device'

/** Is there a real API to talk to? Without one, the app is always a demo. */
export const hasApi = Boolean(import.meta.env.VITE_API_URL)

/** Demo mode: no API, or the page was opened with ?demo in the address. */
export const isDemo =
  !hasApi || new URLSearchParams(globalThis.location?.search ?? '').has('demo')

const store = isDemo ? demoStore : apiStore

// One report per suburb per device every 30 minutes, to stop spam taps.
// The API enforces this too; here it's only used to disable the buttons.
export const REPORT_COOLDOWN_MS = 30 * 60 * 1000

/** All reports, oldest first. */
export const getReports = store.getReports

/** Get told whenever reports change. Returns an unsubscribe function. */
export const subscribe = store.subscribe

/** This year's outages for one suburb. */
export const getHistory = store.getHistory

/**
 * Get told how the connection is doing: { state, loadedAt }.
 * state: 'loading' | 'waking' | 'live' | 'down' | 'demo'
 * loadedAt: when reports last arrived, or null if they never have.
 */
export const subscribeConnection = store.subscribeConnection

/** Check for new reports now. */
export const refresh = store.refresh

/** Put the demo data back. Only does something in demo mode. */
export const resetDemo = () => {
  if (isDemo) demoStore.resetDemo()
}

/** Milliseconds until this device may report on this suburb again (0 = now). */
export function cooldownRemaining(reports, suburbId, now = Date.now()) {
  const me = getDeviceId()
  const mine = reports.filter((r) => r.suburbId === suburbId && r.deviceId === me)
  if (!mine.length) return 0
  const last = Math.max(...mine.map((r) => r.at))
  const wait = last + REPORT_COOLDOWN_MS - (now + store.clockOffset())
  return Math.min(REPORT_COOLDOWN_MS, Math.max(0, wait))
}

/** Add a report. status: 'no_water' | 'low_pressure' | 'restored' */
export async function addReport(suburbId, status) {
  const wait = cooldownRemaining(await store.currentReports(), suburbId)
  if (wait > 0) {
    const err = new Error('cooldown')
    err.waitMs = wait
    throw err
  }
  return store.addReport(suburbId, status)
}
