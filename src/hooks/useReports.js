import { useEffect, useState } from 'react'
import { getReports, subscribe, subscribeConnection } from '../lib/store'

/** Live list of reports. Re-renders when anyone adds one. */
export function useReports() {
  const [reports, setReports] = useState([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let alive = true
    getReports().then((r) => {
      if (alive) {
        setReports(r)
        setLoading(false)
      }
    })
    const unsubscribe = subscribe((r) => setReports([...r].sort((a, b) => a.at - b.at)))
    return () => {
      alive = false
      unsubscribe()
    }
  }, [])

  return { reports, loading }
}

/** How the connection to the server is doing. See subscribeConnection in store.js. */
export function useConnection() {
  const [connection, setConnection] = useState({ state: 'loading', loadedAt: null })
  useEffect(() => subscribeConnection(setConnection), [])
  return connection
}

/** The current time, refreshed every minute so durations keep counting. */
export function useNow(intervalMs = 60_000) {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), intervalMs)
    return () => clearInterval(t)
  }, [intervalMs])
  return now
}
