import { describe, expect, it } from 'vitest'
import { ago, day, duration, shortDuration } from './format'

const MIN = 60 * 1000
const HOUR = 60 * MIN
const DAY = 24 * HOUR

describe('duration', () => {
  it('never says 0 minutes', () => {
    expect(duration(10 * 1000)).toBe('1 minute')
  })

  it('uses singular and plural', () => {
    expect(duration(HOUR)).toBe('1 hour')
    expect(duration(6 * HOUR)).toBe('6 hours')
  })

  it('adds hours under a week, drops them after', () => {
    expect(duration(3 * DAY + 4 * HOUR)).toBe('3 days, 4 hours')
    expect(duration(9 * DAY + 4 * HOUR)).toBe('9 days')
  })
})

describe('shortDuration', () => {
  it('matches duration in short form', () => {
    expect(shortDuration(45 * MIN)).toBe('45m')
    expect(shortDuration(6 * HOUR)).toBe('6h')
    expect(shortDuration(3 * DAY + 4 * HOUR)).toBe('3d 4h')
    expect(shortDuration(9 * DAY)).toBe('9d')
  })
})

describe('day', () => {
  it('uses South African time wherever the reader is', () => {
    expect(day(Date.UTC(2025, 11, 31, 22, 30))).toMatch(/^0?1 Jan$/) // 00:30 in Johannesburg
  })
})

describe('ago', () => {
  it('says "just now" under a minute and keeps only the largest unit', () => {
    expect(ago(20 * 1000)).toBe('just now')
    expect(ago(3 * DAY + 4 * HOUR)).toBe('3 days ago')
  })
})
