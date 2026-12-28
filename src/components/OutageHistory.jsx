import { useEffect, useState } from 'react'
import { getHistory } from '../lib/store'
import { day, duration } from '../lib/format'

const SHOWN = 6

function dates({ startedAt, endedAt }) {
  if (!endedAt) return `Since ${day(startedAt)}`
  const from = day(startedAt)
  const to = day(endedAt)
  return from === to ? from : `${from} to ${to}`
}

function length({ endedBy, durationMs }) {
  // One report and then silence: we know it happened, but not for how long.
  if (endedBy === 'no_reports' && durationMs === 0) return 'Length unknown'
  return duration(durationMs)
}

/**
 * This year's outages for a suburb. Loads again when a report comes in
 * (reportCount changes) or when the server is back (online turns true).
 */
export default function OutageHistory({ suburbId, reportCount, online }) {
  const [history, setHistory] = useState(null)
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    if (!online) return
    let alive = true
    getHistory(suburbId).then(
      (h) => {
        if (!alive) return
        setHistory(h)
        setFailed(false)
      },
      () => alive && setFailed(true),
    )
    return () => {
      alive = false
    }
  }, [suburbId, reportCount, online])

  let body
  if (failed) body = <p className="outages__summary">Couldn't load the outage history.</p>
  else if (!history) body = <p className="outages__summary">{online ? 'Loading' : 'Not loaded yet'}</p>
  else if (!history.outageCount) body = <p className="outages__summary">None reported.</p>
  else {
    const { outageCount, totalMs, outages } = history
    const count = `${outageCount} outage${outageCount === 1 ? '' : 's'}`
    body = (
      <>
        <p className="outages__summary">
          {totalMs > 0 ? `${count}, ${duration(totalMs)} without water` : count}
        </p>
        <ol className="outages">
          {outages.slice(0, SHOWN).map((o) => (
            <li key={o.startedAt} className="outages__item">
              <span>{dates(o)}</span>
              <span
                className="outages__length"
                title={o.endedBy === 'no_reports' ? 'Nobody reported the water back on' : undefined}
              >
                {length(o)}
              </span>
            </li>
          ))}
        </ol>
      </>
    )
  }

  return (
    <section className="detail__history" aria-labelledby="outages-title">
      <h3 id="outages-title">{history ? `Outages in ${history.year}` : 'Outages this year'}</h3>
      {body}
    </section>
  )
}
