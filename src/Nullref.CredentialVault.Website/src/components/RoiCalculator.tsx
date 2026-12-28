import { useId, useState } from 'react'
import { BLANK_INPUTS, calculateRoi, defaultDaysWith, formatDollars, roiSummary, type RoiInputs } from '../lib/roi'

interface NumberFieldProps {
  label: string
  value: number
  onChange: (value: number) => void
  max: number
  step?: number
  unit?: string
  hint?: string
}

/** A slider with a number box beside it. Both edit the same value; the box accepts anything the slider cannot reach. */
function NumberField({ label, value, onChange, max, step = 1, unit, hint }: NumberFieldProps) {
  const id = useId()
  return (
    <div className="field roi-field">
      <label htmlFor={`${id}-n`}>{label}</label>
      <div className="roi-control">
        <input type="range" aria-label={`${label} (slider)`} min={0} max={Math.max(max, value)} step={step} value={value} onChange={(e) => onChange(Number(e.target.value))} />
        <input
          id={`${id}-n`}
          type="number"
          inputMode="decimal"
          min={0}
          step={step}
          value={Number.isFinite(value) ? value : 0}
          aria-describedby={hint ? `${id}-hint` : undefined}
          onChange={(e) => onChange(e.target.value === '' ? 0 : Number(e.target.value))}
        />
        {unit && <span className="muted small">{unit}</span>}
      </div>
      {hint && (
        <span className="hint" id={`${id}-hint`}>
          {hint}
        </span>
      )}
    </div>
  )
}

function Output({ label, value, note }: { label: string; value: string; note?: string }) {
  return (
    <div className="roi-output">
      <div className="value">{value}</div>
      <div className="label">{label}</div>
      {note && <div className="muted small">{note}</div>}
    </div>
  )
}

/**
 * The calculator. `initial` pre-fills it (the in-app page passes the agency's own Insights figures); the public page passes
 * nothing. Every output is labelled as an estimate from the numbers entered.
 */
export function RoiCalculator({ initial, filledFrom }: { initial?: Partial<RoiInputs>; filledFrom?: string }) {
  const [inputs, setInputs] = useState<RoiInputs>({ ...BLANK_INPUTS, ...initial })
  const [withOverride, setWithOverride] = useState<number | null>(initial?.daysToClearWith ?? null)
  const [copied, setCopied] = useState(false)

  const effective: RoiInputs = { ...inputs, daysToClearWith: withOverride ?? defaultDaysWith(inputs.daysToClearNow) }
  const result = calculateRoi(effective)
  const set = <K extends keyof RoiInputs>(key: K) => (value: RoiInputs[K]) => setInputs((current) => ({ ...current, [key]: value }))

  async function copy() {
    try {
      await navigator.clipboard.writeText(roiSummary(effective, result))
      setCopied(true)
      setTimeout(() => setCopied(false), 2500)
    } catch {
      setCopied(false)
    }
  }

  return (
    <div className="roi">
      {filledFrom && <p className="notice info">{filledFrom}</p>}
      <div className="roi-grid">
        <form className="roi-inputs" onSubmit={(e) => e.preventDefault()} aria-label="Your numbers">
          <fieldset>
            <legend>Placements</legend>
            <NumberField label="Placements per year" value={inputs.placementsPerYear} onChange={set('placementsPerYear')} max={2000} />
            <NumberField label="Average bill rate" value={inputs.billRateHourly} onChange={set('billRateHourly')} max={250} unit="$ per hour" />
            <NumberField label="Hours per week" value={inputs.hoursPerWeek} onChange={set('hoursPerWeek')} max={60} />
            <NumberField label="Gross margin" value={inputs.grossMarginPercent} onChange={set('grossMarginPercent')} max={100} unit="%" />
          </fieldset>
          <fieldset>
            <legend>Speed</legend>
            <NumberField label="Days from offer to cleared, today" value={inputs.daysToClearNow} onChange={set('daysToClearNow')} max={180} />
            <NumberField
              label="Days from offer to cleared, with Credential Vault"
              value={effective.daysToClearWith}
              onChange={setWithOverride}
              max={180}
              hint="Your estimate. It starts five days under today's figure; change it to what you expect."
            />
          </fieldset>
          <fieldset>
            <legend>Your credentialing team</legend>
            <NumberField label="Credentialers on staff" value={inputs.credentialers} onChange={set('credentialers')} max={50} />
            <NumberField label="Loaded cost per credentialer" value={inputs.loadedCostPerCredentialer} onChange={set('loadedCostPerCredentialer')} max={200000} step={1000} unit="$ per year" />
            <NumberField label="Clinicians per credentialer today" value={inputs.cliniciansPerCredentialer} onChange={set('cliniciansPerCredentialer')} max={500} />
            <NumberField label="Checks done without a person" value={inputs.automationPercent} onChange={set('automationPercent')} max={100} unit="%" hint="Your estimate of the share of license and exclusion checks handled automatically." />
          </fieldset>
          <fieldset>
            <legend>Lapsed credentials (optional)</legend>
            <NumberField label="Incidents per year" value={inputs.incidentsPerYear} onChange={set('incidentsPerYear')} max={100} />
            <NumberField label="Cost per incident" value={inputs.costPerIncident} onChange={set('costPerIncident')} max={100000} step={500} unit="$" />
            <NumberField label="Share an earlier warning would catch" value={inputs.incidentsCaughtPercent} onChange={set('incidentsCaughtPercent')} max={100} unit="%" hint="Your estimate." />
          </fieldset>
          <fieldset>
            <legend>Price (optional)</legend>
            <NumberField label="What you would pay per year" value={inputs.annualPrice} onChange={set('annualPrice')} max={200000} step={500} unit="$ per year" />
          </fieldset>
        </form>

        <section className="roi-results" aria-labelledby="roi-results-title" aria-live="polite">
          <h2 id="roi-results-title">What it could be worth</h2>
          <p className="muted small">Estimate based on the numbers you entered.</p>
          {!result.hasInputs ? (
            <div className="empty">Enter your placements, bill rate and days to clear to see an estimate.</div>
          ) : (
            <>
              <Output label="Billable revenue recovered per year" value={formatDollars(result.revenueRecovered)} note={`${result.daysSaved} days sooner on each placement`} />
              <Output label="Gross margin recovered per year" value={formatDollars(result.marginRecovered)} />
              <Output
                label="Credentialer capacity freed"
                value={`${result.capacityFreedFte.toFixed(1)} FTE`}
                note={
                  result.cliniciansPerCredentialerWith > 0
                    ? `${formatDollars(result.capacityFreedCost)} per year; about ${Math.round(result.cliniciansPerCredentialerWith)} clinicians per credentialer instead of ${inputs.cliniciansPerCredentialer}`
                    : `${formatDollars(result.capacityFreedCost)} per year`
                }
              />
              {result.incidentCostAvoided > 0 && <Output label="Lapsed-credential cost avoided per year" value={formatDollars(result.incidentCostAvoided)} />}
              <Output label="Total estimated annual benefit" value={formatDollars(result.totalAnnualBenefit)} />
              {result.netBenefit !== null && (
                <Output
                  label="Net of the price you entered"
                  value={formatDollars(result.netBenefit)}
                  note={result.paybackMonths !== null ? `Pays for itself in about ${result.paybackMonths.toFixed(1)} months` : undefined}
                />
              )}
              <div className="row">
                <button type="button" className="btn" onClick={copy}>
                  {copied ? 'Copied' : 'Copy summary'}
                </button>
                <button type="button" className="btn" onClick={() => window.print()}>
                  Download as PDF
                </button>
              </div>
            </>
          )}
        </section>
      </div>

      <details className="roi-how">
        <summary>How we calculate this</summary>
        <ul>
          <li>Revenue recovered = placements &times; days saved &times; (hours per week &divide; 7) &times; bill rate. Each day sooner is a day billed that would otherwise be lost.</li>
          <li>Gross margin recovered = revenue recovered &times; gross margin.</li>
          <li>Capacity freed = credentialers &times; the share of checks done without a person (capped at 90%), valued at the loaded cost you entered.</li>
          <li>Lapsed-credential cost avoided = incidents &times; cost per incident &times; the share you expect an earlier warning to catch.</li>
          <li>Payback = price &divide; (total annual benefit &divide; 12).</li>
        </ul>
        <p className="muted small">The days saved, the automation share and the share caught are your estimates. Nothing on this page is a measured result for any customer.</p>
      </details>
    </div>
  )
}
