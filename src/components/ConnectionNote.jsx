import { hasApi, isDemo, refresh } from '../lib/store'
import { time } from '../lib/format'

/** The line above the list: demo label, server waking up, or server down. */
export default function ConnectionNote({ connection }) {
  const { state, loadedAt } = connection

  if (isDemo && hasApi) {
    return (
      <p className="note">
        <strong>Demo data.</strong> These reports are made up. <a href="./">See live reports</a>
      </p>
    )
  }

  let text = null
  if (state === 'waking') text = 'The server is waking up. This can take a minute.'
  if (state === 'down')
    text = loadedAt
      ? `Can't reach the server. Showing reports from ${time(loadedAt)}.`
      : "Can't reach the server, so there are no reports to show yet."

  // The wrapper is always there so screen readers announce text added to it.
  return (
    <div role="status">
      {text && (
        <p className="note">
          {text}{' '}
          {state === 'down' && (
            <button type="button" className="link-button" onClick={refresh}>
              Try again
            </button>
          )}
        </p>
      )}
    </div>
  )
}
