// Which map tiles to draw under the suburb markers.
//
// CARTO's light basemap matches the design, but since September 2026 it
// needs a key (free for non-commercial use, 5 million tiles a month).
// Get one at https://carto.com/basemaps/apikey and put it in .env.local as
// VITE_CARTO_KEY. Without a key, CARTO stamps "API KEY REQUIRED" on every
// tile, so we fall back to OpenStreetMap's own tiles and grey them out in
// CSS (.map--osm) so they stay as quiet as the CARTO ones.

const cartoKey = import.meta.env.VITE_CARTO_KEY

const OSM_CREDIT = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'

export const TILES = cartoKey
  ? {
      name: 'carto',
      url: `https://{s}.basemaps.cartocdn.com/rastertiles/light_all/{z}/{x}/{y}.png?key=${cartoKey}`,
      subdomains: 'abcd',
      attribution: `${OSM_CREDIT}, &copy; <a href="https://carto.com/attribution/">CARTO</a>`,
    }
  : {
      name: 'osm',
      url: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
      subdomains: '',
      attribution: OSM_CREDIT,
    }
