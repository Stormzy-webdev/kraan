import { describe, expect, it } from 'vitest'
import { allStatuses, gaugeLevel, gaugeStep, suburbStatus } from './status'

const HOUR = 60 * 60 * 1000
const DAY = 24 * HOUR
const NOW = Date.UTC(2026, 10, 26, 12) // fixed clock so results never drift

// Build reports from [status, hoursAgo] pairs, oldest first like the store returns them.
function reports(...pairs) {
  return pairs.map(([status, hoursAgo], i) => ({
    id: `r${i}`,
    suburbId: 'melville',
    status,
    at: NOW - hoursAgo * HOUR,
    deviceId: `d${i}`,
  }))
}

describe('suburbStatus', () => {
  it('is unknown with no reports', () => {
    expect(suburbStatus([], NOW)).toEqual({ state: 'unknown' })
  })

  it('dates an outage from the oldest report since water was last back', () => {
    const r = reports(['no_water', 100], ['restored', 80], ['no_water', 30], ['no_water', 10], ['no_water', 2])
    const s = suburbStatus(r, NOW)
    expect(s.state).toBe('dry')
    expect(s.since).toBe(NOW - 30 * HOUR) // not 100h: that outage ended
    expect(s.lastAt).toBe(NOW - 2 * HOUR)
    expect(s.confirmations).toBe(3)
  })

  it('shows low pressure when the latest report says so, keeping the original start', () => {
    const s = suburbStatus(reports(['no_water', 20], ['low_pressure', 3]), NOW)
    expect(s.state).toBe('low')
    expect(s.since).toBe(NOW - 20 * HOUR)
  })

  it('drops an outage nobody has reported on for 3 days', () => {
    expect(suburbStatus(reports(['no_water', 3 * 24 - 1]), NOW).state).toBe('dry')
    expect(suburbStatus(reports(['no_water', 3 * 24 + 1]), NOW).state).toBe('unknown')
  })

  it('shows "back on" for 24 hours with how long the outage lasted', () => {
    const r = reports(['no_water', 50], ['no_water', 30], ['restored', 5], ['restored', 4])
    const s = suburbStatus(r, NOW)
    expect(s.state).toBe('restored')
    expect(s.since).toBe(NOW - 5 * HOUR) // first "water's back"
    expect(s.confirmations).toBe(2)
    expect(s.outageMs).toBe(45 * HOUR) // 50h ago to 5h ago
  })

  it('starts a new outage after more than 3 days of silence', () => {
    const joined = suburbStatus(reports(['no_water', 74], ['no_water', 2]), NOW) // exactly 3 days apart
    expect(joined.since).toBe(NOW - 74 * HOUR)
    const split = suburbStatus(reports(['no_water', 75], ['no_water', 2]), NOW)
    expect(split.since).toBe(NOW - 2 * HOUR)
    expect(split.confirmations).toBe(1)
  })

  it('has no outage length when "water\'s back" comes after more than 3 days of silence', () => {
    const s = suburbStatus(reports(['no_water', 90], ['restored', 2]), NOW)
    expect(s.state).toBe('restored')
    expect(s.outageMs).toBeUndefined()
  })

  it('stops showing "back on" after 24 hours', () => {
    expect(suburbStatus(reports(['no_water', 40], ['restored', 25]), NOW).state).toBe('unknown')
  })

  it('has no outage length when the only reports are "water\'s back"', () => {
    const s = suburbStatus(reports(['restored', 2]), NOW)
    expect(s.state).toBe('restored')
    expect(s.outageMs).toBeUndefined()
  })
})

describe('allStatuses', () => {
  it('gives every suburb a state, including ones with no reports', () => {
    const r = [{ id: 'a', suburbId: 'melville', status: 'no_water', at: NOW - HOUR, deviceId: 'd' }]
    const out = allStatuses(r, [{ id: 'melville' }, { id: 'linden' }], NOW)
    expect(out.melville.state).toBe('dry')
    expect(out.linden.state).toBe('unknown')
    expect(out.linden.reports).toEqual([])
  })
})

describe('dry gauge', () => {
  it('is empty with no outage', () => {
    expect(gaugeLevel(0)).toBe(0)
  })

  it('fills one equal fifth per step', () => {
    expect(gaugeLevel(3 * HOUR)).toBeCloseTo(0.1) // halfway to the 6h mark
    expect(gaugeLevel(6 * HOUR)).toBeCloseTo(0.2)
    expect(gaugeLevel(DAY)).toBeCloseTo(0.4)
    expect(gaugeLevel(3 * DAY)).toBeCloseTo(0.6)
    expect(gaugeLevel(7 * DAY)).toBeCloseTo(1)
    expect(gaugeLevel(30 * DAY)).toBe(1)
  })

  it('reports which step an outage is in', () => {
    expect(gaugeStep(HOUR)).toBe(0)
    expect(gaugeStep(2 * DAY)).toBe(2)
    expect(gaugeStep(10 * DAY)).toBe(4)
  })
})
