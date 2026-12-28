import type { CurrentUser, Permission } from './types'

/** True when the signed-in staff seat holds `permission`. A clinician holds none; their access is to their own record. */
export function can(me: CurrentUser | null | undefined, permission: Permission): boolean {
  return !!me && me.role === 'staff' && (me.permissions ?? []).includes(permission)
}

export function canAny(me: CurrentUser | null | undefined, permissions: readonly Permission[]): boolean {
  return permissions.some((p) => can(me, p))
}

/** Where a signed-in user lands: a clinician on their own record, an Executive on Insights, other staff on the dashboard. */
export function homePath(me: CurrentUser): string {
  if (me.role === 'clinician') return '/me'
  return me.seatRole === 'Executive' ? '/staff/insights' : '/staff'
}
