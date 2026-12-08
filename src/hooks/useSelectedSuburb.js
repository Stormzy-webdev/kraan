import { useEffect, useState } from 'react'
import { SUBURB_BY_ID } from '../data/suburbs'

// The open suburb lives in the URL (?suburb=kensington), so a link to a
// suburb can be shared and the browser's back button closes the details.

function suburbFromUrl() {
  const id = new URLSearchParams(window.location.search).get('suburb')
  return SUBURB_BY_ID[id] ? id : null // ignore unknown or mistyped ids
}

/** [selectedId, select]. select(null) closes the details. */
export function useSelectedSuburb() {
  const [selectedId, setSelectedId] = useState(suburbFromUrl)

  // Back and forward buttons
  useEffect(() => {
    const onPop = () => setSelectedId(suburbFromUrl())
    window.addEventListener('popstate', onPop)
    return () => window.removeEventListener('popstate', onPop)
  }, [])

  function select(id) {
    if (id === selectedId) return
    const url = new URL(window.location.href)
    if (id) url.searchParams.set('suburb', id)
    else url.searchParams.delete('suburb')
    window.history.pushState(null, '', url)
    setSelectedId(id)
  }

  return [selectedId, select]
}
