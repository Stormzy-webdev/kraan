import { CITIES } from '../data/suburbs'

function countText(dryCount, { state, loadedAt }) {
  // Until reports have arrived we don't know, so don't say "no outages".
  if (loadedAt === null) return state === 'down' ? 'Reports unavailable' : 'Loading reports'
  if (dryCount === 0) return 'No outages reported'
  return `${dryCount} suburb${dryCount === 1 ? '' : 's'} without water`
}

export default function Header({ cityId, onCityChange, dryCount, connection }) {
  return (
    <header className="header">
      <div className="brand">
        <svg className="brand__mark" viewBox="0 0 32 32" aria-hidden="true">
          <defs>
            <clipPath id="brand-drop">
              <path d="M16 3c-5 6.6-8 11-8 14.8a8 8 0 0 0 16 0C24 14 21 9.6 16 3z" />
            </clipPath>
          </defs>
          <g clipPath="url(#brand-drop)">
            <rect width="32" height="32" fill="var(--limewash)" />
            <rect y="17" width="32" height="15" fill="var(--ochre)" />
          </g>
          <path
            d="M16 3c-5 6.6-8 11-8 14.8a8 8 0 0 0 16 0C24 14 21 9.6 16 3z"
            fill="none"
            stroke="var(--ink)"
            strokeWidth="2"
          />
        </svg>
        <div>
          <h1 className="brand__name">Kraan</h1>
          <p className="brand__line">Is the water on in your suburb?</p>
        </div>
      </div>

      <div className="city-switch" role="radiogroup" aria-label="City">
        {Object.values(CITIES).map((c) => (
          <button
            key={c.id}
            type="button"
            role="radio"
            aria-checked={c.id === cityId}
            onClick={() => onCityChange(c.id)}
          >
            {c.name}
          </button>
        ))}
      </div>

      <p className="header__count" aria-live="polite">
        {countText(dryCount, connection)}
      </p>
    </header>
  )
}
