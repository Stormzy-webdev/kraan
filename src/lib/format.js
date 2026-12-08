const MIN = 60 * 1000
const HOUR = 60 * MIN
const DAY = 24 * HOUR

const plural = (n, word) => `${n} ${word}${n === 1 ? '' : 's'}`

/** "45 minutes", "6 hours", "3 days, 4 hours" */
export function duration(ms) {
  if (ms < HOUR) return plural(Math.max(1, Math.floor(ms / MIN)), 'minute')
  if (ms < DAY) return plural(Math.floor(ms / HOUR), 'hour')
  const days = Math.floor(ms / DAY)
  const hours = Math.floor((ms % DAY) / HOUR)
  return hours && days < 7 ? `${plural(days, 'day')}, ${plural(hours, 'hour')}` : plural(days, 'day')
}

/** Short form for list rows: "45m", "6h", "3d 4h" */
export function shortDuration(ms) {
  if (ms < HOUR) return `${Math.max(1, Math.floor(ms / MIN))}m`
  if (ms < DAY) return `${Math.floor(ms / HOUR)}h`
  const days = Math.floor(ms / DAY)
  const hours = Math.floor((ms % DAY) / HOUR)
  return hours && days < 7 ? `${days}d ${hours}h` : `${days}d`
}

/** "2 hours ago" */
export function ago(ms) {
  if (ms < MIN) return 'just now'
  return `${duration(ms).split(',')[0]} ago`
}

const dateFmt = new Intl.DateTimeFormat('en-ZA', {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
})

/** "Sun 23 Nov, 14:10" */
export function when(ts) {
  return dateFmt.format(new Date(ts))
}
