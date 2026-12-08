import { GAUGE_STEPS, gaugeLevel, gaugeStep } from '../lib/status'

// "Dry gauge past the 3 days mark"
function gaugeLabel(ms, level) {
  if (!level) return 'Dry gauge empty'
  const step = gaugeStep(ms)
  if (step === 0) return 'Dry gauge below the 6h mark'
  return `Dry gauge past the ${GAUGE_STEPS[step - 1].label} mark`
}

/**
 * The dry gauge: a depth scale, like the markings on a dam wall.
 * It fills with ochre from the top as an outage goes on.
 *
 * size="sm" is the thin strip in list rows; size="lg" has tick labels.
 */
export default function DryGauge({ ms = 0, state = 'dry', size = 'sm' }) {
  const level = state === 'dry' || state === 'low' ? gaugeLevel(ms) : 0
  const steps = GAUGE_STEPS.length

  return (
    // The small gauge in list rows repeats the row's text, so screen readers
    // skip it. The large one says which mark on the scale the outage has passed.
    <div
      className={`gauge gauge--${size} gauge--${state}`}
      {...(size === 'lg'
        ? { role: 'img', 'aria-label': gaugeLabel(ms, level) }
        : { 'aria-hidden': true })}
    >
      <div className="gauge__track">
        <div className="gauge__fill" style={{ height: `${level * 100}%` }} />
        {Array.from({ length: steps - 1 }, (_, i) => (
          <span key={i} className="gauge__tick" style={{ top: `${((i + 1) / steps) * 100}%` }} />
        ))}
      </div>
      {size === 'lg' && (
        <ol className="gauge__labels" aria-hidden="true">
          {GAUGE_STEPS.slice(0, -1).map((s, i) => (
            <li key={s.label} style={{ top: `${((i + 1) / steps) * 100}%` }}>
              {s.label}
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}
