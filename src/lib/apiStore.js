// Live mode: real reports from the C# API. Only store.js imports this file.
//
// It asks for new reports every 60 seconds, but only while the tab is visible,
// so a forgotten tab doesn't use up the API's free minutes.

import { getDeviceId } from './device'

const API_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '')

export const POLL_MS = 60_000
// After this long without a first answer, say that the server is waking up.
const WAKING_AFTER_MS = 4_000
// The free database sleeps when nobody uses it and needs about a minute to wake.
const TIMEOUT_MS = 90_000

let reports = [] // oldest first
let connection = { state: 'loading', loadedAt: null }

// The newest report the server has *listed* for us. Our own new report doesn't
// move this on, or we'd skip reports others sent just before it.
let syncedTo = null

let inFlight = null // the check that's busy, if any
let lastCheck = null // when the last check finished
let timer = null

// How far the server's clock is ahead of this device's. Phones can be wrong by an hour.
let clockOffsetMs = 0

const listeners = new Set()
const connectionListeners = new Set()

function setConnection(next) {
  connection = next
  connectionListeners.forEach((fn) => fn(next))
}

async function request(path, options = {}) {
  const res = await fetch(API_URL + path, {
    ...options,
    headers: { ...options.headers, 'X-Device-Id': getDeviceId() },
    signal: AbortSignal.timeout(TIMEOUT_MS),
  })
  // Every answer says what time the server thinks it is.
  const serverTime = Date.parse(res.headers.get('Date'))
  if (!Number.isNaN(serverTime)) clockOffsetMs = serverTime - Date.now()
  if (res.ok) return res.json()

  // The API explains errors as { error, message, waitMs? }.
  const body = await res.json().catch(() => ({}))
  const err = new Error(body.error ?? 'unavailable')
  err.waitMs = body.waitMs
  throw err
}

/** Add reports we don't have yet, keep them oldest first, tell the UI. */
function merge(incoming) {
  const known = new Set(reports.map((r) => r.id))
  const fresh = incoming.filter((r) => !known.has(r.id))
  if (!fresh.length) return
  reports = [...reports, ...fresh].sort((a, b) => a.at - b.at)
  listeners.forEach((fn) => fn(reports))
}

async function check() {
  const firstLoad = connection.loadedAt === null
  const wakingTimer = firstLoad
    ? setTimeout(() => setConnection({ state: 'waking', loadedAt: null }), WAKING_AFTER_MS)
    : null
  try {
    const query = syncedTo === null ? '' : `?since=${syncedTo}`
    const incoming = await request(`/api/reports${query}`)
    if (incoming.length) syncedTo = incoming[incoming.length - 1].at
    merge(incoming)
    setConnection({ state: 'live', loadedAt: Date.now() })
  } catch {
    // Keep whatever we already have. The UI says how old it is.
    setConnection({ state: 'down', loadedAt: connection.loadedAt })
  } finally {
    clearTimeout(wakingTimer)
    lastCheck = Date.now()
    inFlight = null
    scheduleNext()
  }
}

/** Check for new reports now. If a check is already busy, wait for that one. */
export function refresh() {
  inFlight ??= check()
  return inFlight
}

/** Plan the next check, unless nobody is looking. */
function scheduleNext() {
  clearTimeout(timer)
  if (!listeners.size || document.hidden || inFlight || lastCheck === null) return
  timer = setTimeout(refresh, Math.max(0, lastCheck + POLL_MS - Date.now()))
}

export async function getReports() {
  await refresh()
  return reports
}

/** Add this to the device's time to get the server's, which report times use. */
export const clockOffset = () => clockOffsetMs

/** What we have right now, without asking the server. */
export async function currentReports() {
  return reports
}

export async function addReport(suburbId, status) {
  const report = await request('/api/reports', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ suburbId, status }),
  })
  merge([report])
  refresh()
  return report
}

export function getHistory(suburbId) {
  return request(`/api/suburbs/${encodeURIComponent(suburbId)}/history`)
}

export function subscribe(fn) {
  listeners.add(fn)
  // Coming back to the tab checks straight away if the last check is old.
  if (listeners.size === 1) document.addEventListener('visibilitychange', scheduleNext)
  scheduleNext()
  return () => {
    listeners.delete(fn)
    if (listeners.size) return
    document.removeEventListener('visibilitychange', scheduleNext)
    clearTimeout(timer)
  }
}

export function subscribeConnection(fn) {
  connectionListeners.add(fn)
  fn(connection)
  return () => connectionListeners.delete(fn)
}
