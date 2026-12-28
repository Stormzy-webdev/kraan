import { useMemo, useState } from 'react'
import SuburbRow from './SuburbRow'

function Section({ title, hint, items, ...rowProps }) {
  if (!items.length && !hint) return null
  return (
    <section className="list-section">
      <h2 className="list-section__title">{title}</h2>
      {items.length ? (
        <ul className="rows">
          {items.map(({ suburb, status }) => (
            <SuburbRow
              key={suburb.id}
              suburb={suburb}
              status={status}
              selected={rowProps.selectedId === suburb.id}
              now={rowProps.now}
              onSelect={rowProps.onSelect}
            />
          ))}
        </ul>
      ) : (
        <p className="list-section__hint">{hint}</p>
      )}
    </section>
  )
}

export default function SuburbList({ suburbs, statuses, watching, now, selectedId, onSelect, loaded, empty }) {
  const [query, setQuery] = useState('')

  const items = useMemo(
    () => suburbs.map((suburb) => ({ suburb, status: statuses[suburb.id] })),
    [suburbs, statuses],
  )

  const q = query.trim().toLowerCase()
  const rowProps = { now, selectedId, onSelect }

  if (q) {
    const results = items.filter(({ suburb }) => suburb.name.toLowerCase().includes(q))
    return (
      <div className="list">
        <Search value={query} onChange={setQuery} />
        <Section
          title={`Suburbs matching "${query.trim()}"`}
          hint="No suburb by that name in this city yet. Try a nearby suburb."
          items={results}
          {...rowProps}
        />
      </div>
    )
  }

  const longestFirst = (a, b) => (a.status.since ?? 0) - (b.status.since ?? 0)
  const newestFirst = (a, b) => (b.status.since ?? 0) - (a.status.since ?? 0)
  const mine = items.filter(({ suburb }) => watching.includes(suburb.id))
  const dry = items.filter((i) => i.status.state === 'dry').sort(longestFirst)
  const low = items.filter((i) => i.status.state === 'low').sort(longestFirst)
  const back = items.filter((i) => i.status.state === 'restored').sort(newestFirst)

  return (
    <div className="list">
      <Search value={query} onChange={setQuery} />
      <Section
        title="Your suburbs"
        hint="Watch a suburb to keep it at the top of this list."
        items={mine}
        {...rowProps}
      />
      <Section title="No water now" items={dry} {...rowProps} />
      <Section title="Low pressure" items={low} {...rowProps} />
      <Section title="Back on in the last day" items={back} {...rowProps} />
      {!loaded && <p className="list-section__hint">Outages will show here once reports load.</p>}
      {empty && (
        <p className="list-section__hint">
          No reports yet. If your taps are dry, find your suburb and report it.{' '}
          <a href="?demo">See demo data</a>
        </p>
      )}
      {loaded && !empty && !dry.length && !low.length && (
        <p className="list-section__hint">
          No outages reported in this city right now. If your taps are dry, find your suburb and report it.
        </p>
      )}
    </div>
  )
}

function Search({ value, onChange }) {
  return (
    <label className="search">
      <span className="visually-hidden">Find your suburb</span>
      <svg viewBox="0 0 20 20" aria-hidden="true" className="search__icon">
        <circle cx="8.5" cy="8.5" r="5.5" fill="none" stroke="currentColor" strokeWidth="2" />
        <path d="M13 13l4.5 4.5" stroke="currentColor" strokeWidth="2" strokeLinecap="round" />
      </svg>
      <input
        type="search"
        placeholder="Find your suburb"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        autoComplete="off"
      />
    </label>
  )
}
