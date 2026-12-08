// Demo reports so the map isn't empty on first load.
// Times are relative to "now" so the demo always looks current.

const HOUR = 60 * 60 * 1000

// [suburbId, status, hoursAgo]
const DEMO = [
  // Kensington: long outage, lots of people confirming
  ['kensington', 'no_water', 220], ['kensington', 'no_water', 210], ['kensington', 'no_water', 170],
  ['kensington', 'no_water', 120], ['kensington', 'no_water', 72], ['kensington', 'no_water', 30],
  ['kensington', 'no_water', 6], ['kensington', 'no_water', 1],
  // Emmarentia: dry for about 4 days
  ['emmarentia', 'no_water', 98], ['emmarentia', 'no_water', 80], ['emmarentia', 'no_water', 50],
  ['emmarentia', 'no_water', 12], ['emmarentia', 'no_water', 2],
  // Midrand: 2 days
  ['midrand', 'no_water', 50], ['midrand', 'no_water', 40], ['midrand', 'no_water', 20], ['midrand', 'no_water', 4],
  // Pimville: just over a day
  ['pimville', 'no_water', 31], ['pimville', 'no_water', 18], ['pimville', 'no_water', 3],
  // Greymont: overnight
  ['greymont', 'no_water', 15], ['greymont', 'no_water', 9],
  // Parkhurst: this morning
  ['parkhurst', 'no_water', 6], ['parkhurst', 'no_water', 5],
  // Melville: low pressure, started dry
  ['melville', 'no_water', 22], ['melville', 'low_pressure', 8], ['melville', 'low_pressure', 2],
  // Alexandra: low pressure
  ['alexandra', 'low_pressure', 3],
  // Brixton: back on after a 2-day outage
  ['brixton', 'no_water', 53], ['brixton', 'no_water', 30], ['brixton', 'restored', 5], ['brixton', 'restored', 4],
  // Bez Valley: back on
  ['bez-valley', 'no_water', 26], ['bez-valley', 'restored', 2],

  // Cape Town
  ['mitchells-plain', 'no_water', 12], ['mitchells-plain', 'no_water', 7], ['mitchells-plain', 'no_water', 1],
  ['bellville', 'low_pressure', 8], ['bellville', 'low_pressure', 3],
  ['woodstock', 'no_water', 20], ['woodstock', 'restored', 6],
]

export function makeSeedReports(now = Date.now()) {
  return DEMO.map(([suburbId, status, hoursAgo], i) => ({
    id: `seed-${i}`,
    suburbId,
    status,
    at: now - hoursAgo * HOUR,
    deviceId: `seed-device-${i}`,
  }))
}
