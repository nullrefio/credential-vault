import { describe, expect, it } from 'vitest'
import { ALERT_TYPE, CREDENTIAL_STATUS, MANUAL_OUTCOMES, SHAREABLE, sourceLabel } from './status'

describe('status', () => {
  it('gives every credential status a label and a glyph, so colour is never the only signal', () => {
    for (const display of Object.values(CREDENTIAL_STATUS)) {
      expect(display.label).not.toBe('')
      expect(display.glyph).not.toBe('')
    }
  })
  it('only lets verified or expiring credentials be shared', () => {
    expect([...SHAREABLE].sort()).toEqual(['Expiring', 'Verified'])
  })
  it('offers a manual result for every outcome except an unattempted one', () => {
    expect(MANUAL_OUTCOMES).toContain('Verified')
    expect(MANUAL_OUTCOMES).not.toContain('Pending')
  })
  it('labels alerts and sources', () => {
    expect(ALERT_TYPE.ExclusionHit.tone).toBe('bad')
    expect(sourceLabel(null)).toBe('\u2014')
    expect(sourceLabel('Manual')).toBe('Checked by a person')
  })
})
