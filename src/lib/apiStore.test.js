import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

const NOW = Date.UTC(2026, 10, 26, 12)
const API = 'https://api.test'

let calls // every request the store made
let respond // what the pretend server answers
let page // stands in for the browser's document
let store

const reply = (body, status = 200, headers = {}) => ({
  ok: status < 400,
  status,
  headers: new Headers(headers),
  json: async () => body,
})
const report = (id, at, extra) => ({ id, suburbId: 'melville', status: 'no_water', at, deviceId: null, ...extra })

beforeEach(async () => {
  vi.useFakeTimers({ now: NOW })
  vi.stubEnv('VITE_API_URL', `${API}/`)
  const saved = {}
  vi.stubGlobal('localStorage', {
    getItem: (k) => saved[k] ?? null,
    setItem: (k, v) => (saved[k] = v),
  })
  page = Object.assign(new EventTarget(), { hidden: false })
  vi.stubGlobal('document', page)
  calls = []
  respond = () => reply([])
  vi.stubGlobal('fetch', async (url, options) => {
    calls.push({ url: url.replace(API, ''), ...options })
    return respond(url, options)
  })
  vi.resetModules() // the store keeps its state in the module, so start clean
  store = await import('./store')
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
  vi.unstubAllEnvs()
})

function setHidden(hidden) {
  page.hidden = hidden
  page.dispatchEvent(new Event('visibilitychange'))
}

describe('live mode', () => {
  it('checks every 60 seconds and only asks for what is new', async () => {
    respond = () => reply([report('a', 1000)])
    store.subscribe(() => {})
    await store.getReports()
    expect(calls.map((c) => c.url)).toEqual(['/api/reports'])
    await vi.advanceTimersByTimeAsync(60_000)
    expect(calls[1].url).toBe('/api/reports?since=1000')
    expect(await store.getReports()).toHaveLength(1) // the repeated report isn't added twice
  })

  it('stops checking while the tab is hidden and catches up when it is back', async () => {
    store.subscribe(() => {})
    await store.getReports()
    setHidden(true)
    await vi.advanceTimersByTimeAsync(10 * 60_000)
    expect(calls).toHaveLength(1)
    setHidden(false)
    await vi.advanceTimersByTimeAsync(0)
    expect(calls).toHaveLength(2)
  })

  it('stops checking when nobody is subscribed', async () => {
    const unsubscribe = store.subscribe(() => {})
    await store.getReports()
    unsubscribe()
    await vi.advanceTimersByTimeAsync(5 * 60_000)
    expect(calls).toHaveLength(1)
  })

  it("doesn't skip other people's reports after sending one", async () => {
    const mine = report('mine', 3000)
    respond = () => reply([report('a', 1000)])
    await store.getReports()
    respond = (url, o) => (o.method === 'POST' ? reply(mine, 201) : reply([report('b', 2000), mine]))
    await store.addReport('melville', 'no_water')
    await vi.advanceTimersByTimeAsync(0)
    expect(calls.at(-1).url).toBe('/api/reports?since=1000') // not 3000
    respond = () => reply([])
    expect((await store.getReports()).map((r) => r.id)).toEqual(['a', 'b', 'mine'])
  })

  it('passes on how long to wait when the server says 429', async () => {
    respond = () => reply({ error: 'cooldown', waitMs: 90_000 }, 429)
    await expect(store.addReport('melville', 'no_water')).rejects.toMatchObject({
      message: 'cooldown',
      waitMs: 90_000,
    })
  })

  it.each([-60, 60])('waits 30 minutes even if the phone clock is %i minutes out', async (minutesOut) => {
    const MINUTE = 60_000
    const serverNow = () => Date.now() - minutesOut * MINUTE
    const mine = report('mine', serverNow(), { deviceId: (await import('./device')).getDeviceId() })
    respond = (url, o) => {
      const headers = { Date: new Date(serverNow()).toUTCString() }
      return o.method === 'POST' ? reply(mine, 201, headers) : reply([mine], 200, headers)
    }
    await store.addReport('melville', 'no_water')
    expect(store.cooldownRemaining([mine], 'melville')).toBe(30 * MINUTE)
    await vi.advanceTimersByTimeAsync(29 * MINUTE)
    expect(store.cooldownRemaining([mine], 'melville')).toBe(MINUTE)
    await vi.advanceTimersByTimeAsync(MINUTE)
    expect(store.cooldownRemaining([mine], 'melville')).toBe(0)
  })

  it('sends the device ID in a header, never in the address', async () => {
    await store.getReports()
    const id = calls[0].headers['X-Device-Id']
    expect(id).toMatch(/^[0-9a-f-]{36}$/)
    expect(calls[0].url).not.toContain(id)
  })

  it('says when the server is waking up, then live', async () => {
    const states = []
    store.subscribeConnection((c) => states.push(c.state))
    respond = () => new Promise((resolve) => setTimeout(() => resolve(reply([])), 20_000))
    const loading = store.getReports()
    await vi.advanceTimersByTimeAsync(20_000)
    await loading
    expect(states).toEqual(['loading', 'waking', 'live'])
  })

  it('says the server is down, keeps the reports it had, and shows no demo data', async () => {
    let connection
    store.subscribeConnection((c) => (connection = c))
    respond = () => {
      throw new TypeError('Failed to fetch')
    }
    expect(await store.getReports()).toEqual([])
    expect(connection).toEqual({ state: 'down', loadedAt: null })

    respond = () => reply([report('a', 1000)])
    await store.getReports()
    respond = () => reply({ error: 'unavailable' }, 503)
    expect(await store.getReports()).toHaveLength(1)
    expect(connection).toEqual({ state: 'down', loadedAt: NOW })
  })
})

describe('demo mode', () => {
  it('is used when no API is set, and never calls the network', async () => {
    vi.stubEnv('VITE_API_URL', '')
    vi.resetModules()
    const demo = await import('./store')
    expect(demo.isDemo).toBe(true)
    expect((await demo.getReports()).length).toBeGreaterThan(0)
    await demo.addReport('linden', 'no_water')
    await expect(demo.addReport('linden', 'no_water')).rejects.toThrow('cooldown')
    const history = await demo.getHistory('kensington', NOW)
    expect(history.outageCount).toBeGreaterThan(0)
    expect(calls).toEqual([])
  })

  it('is used when the page is opened with ?demo', async () => {
    vi.stubGlobal('location', { search: '?demo' })
    vi.resetModules()
    expect((await import('./store')).isDemo).toBe(true)
  })
})
