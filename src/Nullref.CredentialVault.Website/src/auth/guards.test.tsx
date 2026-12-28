import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { CurrentUser } from '../lib/types'

const state = vi.hoisted(() => ({ current: { status: 'anonymous' } as unknown }))
vi.mock('./auth', () => ({ useAuth: () => ({ state: state.current }) }))

import { RequireClinician, RequirePermission, RequireStaff } from './guards'

const staff: CurrentUser = { userId: 's', role: 'staff', displayName: 'S', seatRole: 'Viewer', permissions: ['ClinicianView'] }
const clinician: CurrentUser = { userId: 'c', clinicianId: 'c', role: 'clinician', displayName: 'C', permissions: [] }

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]} future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
      <Routes>
        <Route path="/login" element={<p>login page</p>} />
        <Route path="/me" element={<p>my page</p>} />
        <Route path="/staff" element={<p>staff page</p>} />
        <Route element={<RequireStaff />}>
          <Route path="/staff/area" element={<p>staff area</p>} />
        </Route>
        <Route element={<RequireClinician />}>
          <Route path="/me/area" element={<p>clinician area</p>} />
        </Route>
        <Route element={<RequirePermission permission="ClinicianEdit" />}>
          <Route path="/gated" element={<p>gated</p>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

describe('guards', () => {
  it('sends an anonymous visitor to the login page', () => {
    state.current = { status: 'anonymous' }
    renderAt('/staff/area')
    expect(screen.getByText('login page')).toBeTruthy()
  })
  it('lets staff into the staff area', () => {
    state.current = { status: 'ready', me: staff }
    renderAt('/staff/area')
    expect(screen.getByText('staff area')).toBeTruthy()
  })
  it('sends a clinician away from the staff area to their own page', () => {
    state.current = { status: 'ready', me: clinician }
    renderAt('/staff/area')
    expect(screen.getByText('my page')).toBeTruthy()
  })
  it('sends staff away from the clinician area', () => {
    state.current = { status: 'ready', me: staff }
    renderAt('/me/area')
    expect(screen.getByText('staff page')).toBeTruthy()
  })
  it('explains a missing permission instead of showing a page of 403s', () => {
    state.current = { status: 'ready', me: staff }
    renderAt('/gated')
    expect(screen.getByRole('alert').textContent).toContain('does not include access')
  })
})
