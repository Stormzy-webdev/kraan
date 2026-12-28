import { useEffect, useRef, useState } from 'react'
import DryGauge from './DryGauge'
import OutageHistory from './OutageHistory'
import { addReport, cooldownRemaining } from '../lib/store'
import { ago, duration, when } from '../lib/format'
import { CITIES } from '../data/suburbs'

const ACTIONS = [
  { status: 'no_water', label: 'No water here', done: 'no water' },
  { status: 'low_pressure', label: 'Low pressure', done: 'low pressure' },
  { status: 'restored', label: "Water's back", done: 'water back on' },
]

const REPORT_TEXT = {
  no_water: 'No water',
  low_pressure: 'Low pressure',
  restored: "Water's back",
}

function headline(status, now, loaded) {
  if (!loaded) return { big: 'Not loaded yet', small: 'Waiting for reports from the server.' }
  const { state, since, outageMs } = status
  if (state === 'dry') return { big: duration(now - since), small: 'without water' }
  if (state === 'low') return { big: duration(now - since), small: 'of low pressure' }
  if (state === 'restored')
    return {
      big: `Back on ${ago(now - since)}`,
      small: outageMs ? `after ${duration(outageMs)} without water` : 'Water reported back on',
    }
  return { big: 'No recent reports', small: 'Is your water off? Let your neighbours know.' }
}

function errorText(err, suburbName) {
  if (err.message === 'cooldown') {
    const mins = Math.ceil((err.waitMs ?? 0) / 60000)
    return `You reported on ${suburbName} recently. You can add another update in ${mins} minute${mins === 1 ? '' : 's'}.`
  }
  if (err.message === 'too_many_requests')
    return 'Too many reports from your network. Try again in a few minutes.'
  return "Your report wasn't sent. Check your connection and try again."
}

export default function SuburbDetail({ suburb, status, reports, now, loaded, online, watching, onToggleWatch, onClose }) {
  const [message, setMessage] = useState(null)
  const [busy, setBusy] = useState(false)
  const headingRef = useRef(null)

  // Keyboard and screen reader users: the list they were in has just been
  // replaced by this panel, so move focus to its heading. When the panel
  // closes, put focus back on this suburb's row in the list (next frame,
  // once the list has rendered). If the row isn't there, focus stays put.
  useEffect(() => {
    headingRef.current?.focus()
    const id = suburb.id
    return () =>
      requestAnimationFrame(() => document.querySelector(`.row[data-suburb-id="${id}"]`)?.focus())
  }, [suburb.id])

  const wait = cooldownRemaining(reports, suburb.id, now)
  const { big, small } = headline(status, now, loaded)
  const running = status.state === 'dry' || status.state === 'low'
  const recent = [...status.reports].reverse().slice(0, 8)

  async function report(action) {
    setBusy(true)
    setMessage({ kind: 'none', text: 'Sending your report.' })
    try {
      await addReport(suburb.id, action.status)
      setMessage({ kind: 'ok', text: `Added your report: ${action.done} in ${suburb.name}.` })
    } catch (err) {
      setMessage({ kind: 'wait', text: errorText(err, suburb.name) })
    } finally {
      setBusy(false)
    }
  }

  return (
    <article className={`detail detail--${status.state}`} aria-labelledby="detail-name">
      <div className="detail__top">
        <button type="button" className="link-button" onClick={onClose}>
          All suburbs
        </button>
        <button
          type="button"
          className="watch"
          aria-pressed={watching}
          onClick={() => onToggleWatch(suburb.id)}
        >
          {watching ? 'Watching' : 'Watch this suburb'}
        </button>
      </div>

      <h2 id="detail-name" className="detail__name" ref={headingRef} tabIndex={-1}>
        {suburb.name}
      </h2>
      <p className="detail__city">{CITIES[suburb.city].name}</p>

      <div className="detail__status">
        <DryGauge ms={running ? now - status.since : 0} state={status.state} size="lg" />
        <div className="detail__reading">
          <p className="detail__big">{big}</p>
          <p className="detail__small">{small}</p>
          {running && (
            <dl className="detail__facts">
              <div>
                <dt>First reported</dt>
                <dd>{when(status.since)}</dd>
              </div>
              <div>
                <dt>Latest report</dt>
                <dd>{ago(now - status.lastAt)}</dd>
              </div>
              <div>
                <dt>Reports</dt>
                <dd>{status.confirmations}</dd>
              </div>
            </dl>
          )}
        </div>
      </div>

      <section className="detail__report" aria-labelledby="report-title">
        <h3 id="report-title">What's your tap doing?</h3>
        <div className="actions">
          {ACTIONS.map((a) => (
            <button
              key={a.status}
              type="button"
              className={`action action--${a.status}`}
              disabled={busy || wait > 0}
              onClick={() => report(a)}
            >
              {a.label}
            </button>
          ))}
        </div>
        <p className={`notice notice--${message?.kind ?? 'none'}`} role="status" aria-live="polite">
          {message?.text ??
            (wait > 0
              ? `You can update ${suburb.name} again in ${Math.ceil(wait / 60000)} minutes.`
              : 'Reports are anonymous.')}
        </p>
      </section>

      <OutageHistory suburbId={suburb.id} reportCount={status.reports.length} online={online} />

      {recent.length > 0 && (
        <section className="detail__history" aria-labelledby="history-title">
          <h3 id="history-title">Recent reports</h3>
          <ol className="history">
            {recent.map((r) => (
              <li key={r.id} className={`history__item history__item--${r.status}`}>
                <span>{REPORT_TEXT[r.status]}</span>
                <time dateTime={new Date(r.at).toISOString()} title={when(r.at)}>
                  {ago(now - r.at)}
                </time>
              </li>
            ))}
          </ol>
        </section>
      )}
    </article>
  )
}
