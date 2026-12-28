import { describe, expect, it } from 'vitest'
import { can, canAny } from './permissions'
import type { CurrentUser } from './types'

const staff: CurrentUser = { userId: 's', role: 'staff', displayName: 'S', seatRole: 'Viewer', permissions: ['ClinicianView'] }
const clinician: CurrentUser = { userId: 'c', role: 'clinician', displayName: 'C', permissions: ['ClinicianView'] }

describe('permissions', () => {
  it('grants only what the seat holds', () => {
    expect(can(staff, 'ClinicianView')).toBe(true)
    expect(can(staff, 'ClinicianEdit')).toBe(false)
  })
  it('never grants a clinician a staff permission', () => {
    expect(can(clinician, 'ClinicianView')).toBe(false)
  })
  it('is false when signed out', () => {
    expect(can(null, 'ClinicianView')).toBe(false)
    expect(canAny(undefined, ['ClinicianView'])).toBe(false)
  })
  it('canAny matches one of several', () => {
    expect(canAny(staff, ['ClinicianEdit', 'ClinicianView'])).toBe(true)
  })
})
