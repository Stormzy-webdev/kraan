import { useMemo, useState } from 'react'
import Header from './components/Header'
import ConnectionNote from './components/ConnectionNote'
import MapView from './components/MapView'
import SuburbList from './components/SuburbList'
import SuburbDetail from './components/SuburbDetail'
import { CITIES, SUBURBS, SUBURB_BY_ID } from './data/suburbs'
import { allStatuses } from './lib/status'
import { isDemo, resetDemo } from './lib/store'
import { useConnection, useNow, useReports } from './hooks/useReports'
import { useWatchlist } from './hooks/useWatchlist'
import { useSelectedSuburb } from './hooks/useSelectedSuburb'

export default function App() {
  const { reports } = useReports()
  const connection = useConnection()
  const loaded = connection.loadedAt !== null
  const online = connection.state === 'live' || connection.state === 'demo'
  const now = useNow()
  const { watching, isWatching, toggle } = useWatchlist()
  const [selectedId, setSelectedId] = useSelectedSuburb()
  // Start in the linked suburb's city, if the page was opened from a link.
  const [cityId, setCityId] = useState(() => (selectedId ? SUBURB_BY_ID[selectedId].city : 'jhb'))

  // Back/forward can land on a suburb in the other city; follow it there.
  const selectedCity = selectedId ? SUBURB_BY_ID[selectedId].city : null
  if (selectedCity && selectedCity !== cityId) setCityId(selectedCity)

  const city = CITIES[cityId]
  const suburbs = useMemo(() => SUBURBS.filter((s) => s.city === cityId), [cityId])
  const statuses = useMemo(() => allStatuses(reports, SUBURBS, now), [reports, now])
  const dryCount = suburbs.filter((s) => statuses[s.id].state === 'dry').length

  const selected = selectedId ? SUBURB_BY_ID[selectedId] : null

  // On phones the panel sits under the map, so bring the details into view.
  function selectSuburb(id) {
    setSelectedId(id)
    if (window.matchMedia('(max-width: 760px)').matches) {
      requestAnimationFrame(() => document.getElementById('panel')?.scrollIntoView({ block: 'start' }))
    }
  }

  function changeCity(id) {
    setCityId(id)
    setSelectedId(null)
  }

  return (
    <div className="app">
      <a className="skip-link" href="#panel">
        Skip to suburb list
      </a>
      <Header cityId={cityId} onCityChange={changeCity} dryCount={dryCount} connection={connection} />

      <main className="layout">
        <div className="map-wrap">
          <MapView
            city={city}
            suburbs={suburbs}
            statuses={statuses}
            now={now}
            selectedId={selectedId}
            onSelect={selectSuburb}
          />
          <ul className="legend" aria-label="Map key">
            <li className="legend__item legend__item--dry">No water</li>
            <li className="legend__item legend__item--low">Low pressure</li>
            <li className="legend__item legend__item--restored">Back on</li>
          </ul>
        </div>

        <aside id="panel" className="panel" tabIndex={-1}>
          <ConnectionNote connection={connection} />
          {selected ? (
            <SuburbDetail
              key={selected.id}
              suburb={selected}
              status={statuses[selected.id]}
              reports={reports}
              now={now}
              loaded={loaded}
              online={online}
              watching={isWatching(selected.id)}
              onToggleWatch={toggle}
              onClose={() => setSelectedId(null)}
            />
          ) : (
            <SuburbList
              suburbs={suburbs}
              statuses={statuses}
              loaded={loaded}
              empty={!isDemo && loaded && reports.length === 0}
              watching={watching}
              now={now}
              selectedId={selectedId}
              onSelect={selectSuburb}
            />
          )}
          <footer className="panel__foot">
            <p>
              Reports come from residents and aren't official. For updates from the city, check Johannesburg
              Water or the City of Cape Town.
            </p>
            {isDemo && (
              <p>
                This is demo data saved in your browser.{' '}
                <button type="button" className="link-button" onClick={resetDemo}>
                  Reset demo data
                </button>
              </p>
            )}
          </footer>
        </aside>
      </main>
    </div>
  )
}
