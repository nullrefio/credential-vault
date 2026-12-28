import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { PageSkeleton } from '../components/PageSkeletons'
import { AppShellSkeleton } from '../components/Shells'
import { can } from '../lib/permissions'
import type { Permission } from '../lib/types'
import { useAuth } from './auth'

function useSession() {
  const { state } = useAuth()
  const location = useLocation()
  return { state, location }
}

/** Staff seats only. A clinician who lands on a staff URL is sent to their own page, not shown an error. */
export function RequireStaff() {
  const { state, location } = useSession()
  if (state.status === 'loading') return <AppShellSkeleton />
  if (state.status === 'anonymous') return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (state.me.role !== 'staff') return <Navigate to="/me" replace />
  return <Outlet />
}

export function RequireClinician() {
  const { state, location } = useSession()
  if (state.status === 'loading') return <AppShellSkeleton />
  if (state.status === 'anonymous') return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (state.me.role !== 'clinician') return <Navigate to="/staff" replace />
  return <Outlet />
}

/**
 * Gates a route on a permission. This is a convenience, not security: the API checks the same permission on every call
 * and is the authority. A seat without it sees a plain explanation instead of a page that would only show 403s.
 */
export function RequirePermission({ permission }: { permission: Permission }) {
  const { state } = useAuth()
  if (state.status !== 'ready') return <PageSkeleton />
  if (!can(state.me, permission)) {
    return (
      <div className="notice warn" role="alert">
        Your seat ({state.me.seatRole ?? 'staff'}) does not include access to this page.
      </div>
    )
  }
  return <Outlet />
}
