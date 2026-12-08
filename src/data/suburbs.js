// Suburbs Kraan knows about. Coordinates are approximate suburb centres,
// good enough for placing a marker. Later this can come from a database table.

export const CITIES = {
  jhb: { id: 'jhb', name: 'Johannesburg', center: [-26.16, 28.02], zoom: 11 },
  cpt: { id: 'cpt', name: 'Cape Town', center: [-33.95, 18.55], zoom: 11 },
}

export const SUBURBS = [
  // Johannesburg
  { id: 'melville', name: 'Melville', city: 'jhb', lat: -26.1757, lng: 28.0081 },
  { id: 'auckland-park', name: 'Auckland Park', city: 'jhb', lat: -26.1837, lng: 28.0035 },
  { id: 'emmarentia', name: 'Emmarentia', city: 'jhb', lat: -26.1592, lng: 28.0108 },
  { id: 'parkhurst', name: 'Parkhurst', city: 'jhb', lat: -26.138, lng: 28.018 },
  { id: 'linden', name: 'Linden', city: 'jhb', lat: -26.139, lng: 27.993 },
  { id: 'northcliff', name: 'Northcliff', city: 'jhb', lat: -26.145, lng: 27.97 },
  { id: 'greymont', name: 'Greymont', city: 'jhb', lat: -26.164, lng: 27.969 },
  { id: 'newlands-jhb', name: 'Newlands', city: 'jhb', lat: -26.172, lng: 27.96 },
  { id: 'coronationville', name: 'Coronationville', city: 'jhb', lat: -26.183, lng: 27.974 },
  { id: 'brixton', name: 'Brixton', city: 'jhb', lat: -26.192, lng: 28.0 },
  { id: 'kensington', name: 'Kensington', city: 'jhb', lat: -26.193, lng: 28.104 },
  { id: 'bez-valley', name: 'Bezuidenhout Valley', city: 'jhb', lat: -26.187, lng: 28.088 },
  { id: 'yeoville', name: 'Yeoville', city: 'jhb', lat: -26.182, lng: 28.06 },
  { id: 'berea', name: 'Berea', city: 'jhb', lat: -26.183, lng: 28.052 },
  { id: 'rosebank', name: 'Rosebank', city: 'jhb', lat: -26.146, lng: 28.043 },
  { id: 'sandton', name: 'Sandton', city: 'jhb', lat: -26.107, lng: 28.056 },
  { id: 'alexandra', name: 'Alexandra', city: 'jhb', lat: -26.103, lng: 28.096 },
  { id: 'randburg', name: 'Randburg', city: 'jhb', lat: -26.094, lng: 28.001 },
  { id: 'fourways', name: 'Fourways', city: 'jhb', lat: -26.018, lng: 28.009 },
  { id: 'midrand', name: 'Midrand', city: 'jhb', lat: -25.999, lng: 28.126 },
  { id: 'orlando-west', name: 'Orlando West', city: 'jhb', lat: -26.235, lng: 27.91 },
  { id: 'pimville', name: 'Pimville', city: 'jhb', lat: -26.268, lng: 27.9 },

  // Cape Town
  { id: 'bellville', name: 'Bellville', city: 'cpt', lat: -33.9, lng: 18.629 },
  { id: 'parow', name: 'Parow', city: 'cpt', lat: -33.9, lng: 18.59 },
  { id: 'goodwood', name: 'Goodwood', city: 'cpt', lat: -33.91, lng: 18.55 },
  { id: 'durbanville', name: 'Durbanville', city: 'cpt', lat: -33.832, lng: 18.65 },
  { id: 'kuils-river', name: 'Kuils River', city: 'cpt', lat: -33.93, lng: 18.68 },
  { id: 'mitchells-plain', name: 'Mitchells Plain', city: 'cpt', lat: -34.045, lng: 18.618 },
  { id: 'khayelitsha', name: 'Khayelitsha', city: 'cpt', lat: -34.04, lng: 18.677 },
  { id: 'gugulethu', name: 'Gugulethu', city: 'cpt', lat: -33.98, lng: 18.57 },
  { id: 'athlone', name: 'Athlone', city: 'cpt', lat: -33.964, lng: 18.505 },
  { id: 'claremont', name: 'Claremont', city: 'cpt', lat: -33.984, lng: 18.465 },
  { id: 'observatory', name: 'Observatory', city: 'cpt', lat: -33.938, lng: 18.472 },
  { id: 'woodstock', name: 'Woodstock', city: 'cpt', lat: -33.928, lng: 18.447 },
  { id: 'sea-point', name: 'Sea Point', city: 'cpt', lat: -33.915, lng: 18.387 },
]

export const SUBURB_BY_ID = Object.fromEntries(SUBURBS.map((s) => [s.id, s]))
