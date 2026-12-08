import { useCallback, useEffect, useState } from 'react'

const KEY = 'kraan.watching'

function read() {
  try {
    return JSON.parse(localStorage.getItem(KEY)) || []
  } catch {
    return []
  }
}

/** Suburbs the person follows. Stored on this device only. */
export function useWatchlist() {
  const [ids, setIds] = useState(read)

  useEffect(() => {
    try {
      localStorage.setItem(KEY, JSON.stringify(ids))
    } catch {
      /* storage unavailable */
    }
  }, [ids])

  const toggle = useCallback(
    (id) => setIds((cur) => (cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id])),
    [],
  )

  return { watching: ids, isWatching: (id) => ids.includes(id), toggle }
}
