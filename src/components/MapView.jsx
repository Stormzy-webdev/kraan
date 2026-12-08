import { useEffect } from 'react'
import { CircleMarker, MapContainer, TileLayer, Tooltip, useMap } from 'react-leaflet'
import { gaugeStep } from '../lib/status'
import { shortDuration } from '../lib/format'
import { TILES } from '../lib/tiles'

// Same colours as the CSS tokens. Leaflet draws SVG with inline styles,
// so the values live here too.
const COLOURS = {
  dry: '#C98E1F',
  low: '#8FA9A8',
  restored: '#137C86',
  unknown: '#C7CCC5',
  ink: '#0F2A33',
}

const TOOLTIP_TEXT = {
  dry: (t) => `No water, ${t}`,
  low: (t) => `Low pressure, ${t}`,
  restored: (t) => `Back on ${t} ago`,
  unknown: () => 'No recent reports',
}

// Moves the map when the city or selected suburb changes.
// Takes plain numbers so it doesn't re-run on every render.
function FlyTo({ lat, lng, zoom }) {
  const map = useMap()
  useEffect(() => {
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    if (reduce) map.setView([lat, lng], zoom)
    else map.flyTo([lat, lng], zoom, { duration: 0.8 })
  }, [map, lat, lng, zoom])
  return null
}

const drawOrder = (state) => (state === 'unknown' ? 0 : 1)

export default function MapView({ city, suburbs, statuses, now, selectedId, onSelect }) {
  const selected = suburbs.find((s) => s.id === selectedId)
  const center = selected ? [selected.lat, selected.lng] : city.center
  const zoom = selected ? 13 : city.zoom

  return (
    <MapContainer
      className={`map map--${TILES.name}`}
      center={city.center}
      zoom={city.zoom}
      zoomControl={false}
      attributionControl
      scrollWheelZoom
    >
      <TileLayer url={TILES.url} attribution={TILES.attribution} subdomains={TILES.subdomains} maxZoom={19} />
      <FlyTo lat={center[0]} lng={center[1]} zoom={zoom} />

      {/* Quiet suburbs first, so outages draw on top */}
      {[...suburbs]
        .sort((a, b) => drawOrder(statuses[a.id].state) - drawOrder(statuses[b.id].state))
        .map((s) => {
          const st = statuses[s.id]
          const elapsed = st.since ? now - st.since : 0
          const running = st.state === 'dry' || st.state === 'low'
          const radius = running ? 7 + gaugeStep(elapsed) * 3 : st.state === 'restored' ? 7 : 5
          const isSelected = s.id === selectedId
          return (
            <CircleMarker
              key={s.id}
              center={[s.lat, s.lng]}
              radius={radius}
              pathOptions={{
                color: isSelected ? COLOURS.ink : '#ffffff',
                weight: isSelected ? 3 : 1.5,
                fillColor: COLOURS[st.state],
                fillOpacity: st.state === 'unknown' ? 0.9 : 0.85,
              }}
              eventHandlers={{ click: () => onSelect(s.id) }}
            >
              <Tooltip direction="top" offset={[0, -radius]} className="map-tip">
                <strong>{s.name}</strong>
                <br />
                {TOOLTIP_TEXT[st.state](shortDuration(elapsed))}
              </Tooltip>
            </CircleMarker>
          )
        })}
    </MapContainer>
  )
}
