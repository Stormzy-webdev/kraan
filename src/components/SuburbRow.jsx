import DryGauge from './DryGauge'
import { shortDuration } from '../lib/format'

const STATE_TEXT = {
  dry: 'No water',
  low: 'Low pressure',
  restored: 'Back on',
  unknown: 'No recent reports',
}

export default function SuburbRow({ suburb, status, now, selected, onSelect }) {
  const { state, since, confirmations } = status
  const running = state === 'dry' || state === 'low'
  const elapsed = since ? now - since : 0

  return (
    <li>
      <button
        type="button"
        className={`row row--${state}`}
        data-suburb-id={suburb.id}
        aria-current={selected ? 'true' : undefined}
        onClick={() => onSelect(suburb.id)}
      >
        <DryGauge ms={elapsed} state={state} />
        <span className="row__main">
          <span className="row__name">{suburb.name}</span>
          <span className="row__state">
            {STATE_TEXT[state]}
            {state === 'restored' && ` ${shortDuration(elapsed)} ago`}
            {running && confirmations > 1 && `, ${confirmations} reports`}
          </span>
        </span>
        {running && <span className="row__time">{shortDuration(elapsed)}</span>}
      </button>
    </li>
  )
}
