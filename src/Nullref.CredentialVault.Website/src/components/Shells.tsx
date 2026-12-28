import { Suspense, type ReactNode } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth, useMe } from '../auth/auth'
import { can } from '../lib/permissions'
import { ThemeToggle } from './ThemeToggle'
import { IconBell, IconDashboard, IconGear, IconId, IconMail, IconPacket, IconPeople, IconQueue, IconSeat } from './icons'
import { Seal } from './Seal'
import { FormCardSkeleton, PageSkeleton } from './PageSkeletons'
import { Skeleton, SkeletonRegion } from './Skeleton'
import { DemoGuide } from './DemoGuide'
import { DEMO_MODE } from '../lib/demo'
import type { Permission } from '../lib/types'

export function Brand({ to }: { to: string }) {
  return (
    <NavLink to={to} className="brand">
      <Seal size={28} />
      Credential Vault
    </NavLink>
  )
}

interface NavItem {
  to: string
  label: string
  icon: ReactNode
  permission?: Permission
  end?: boolean
}

const STAFF_NAV: NavItem[] = [
  { to: '/staff/insights', label: 'Insights', icon: <IconDashboard />, permission: 'InsightsView' },
  { to: '/staff', label: 'Dashboard', icon: <IconDashboard />, end: true },
  { to: '/staff/clinicians', label: 'Clinicians', icon: <IconPeople />, permission: 'ClinicianView' },
  { to: '/staff/assignments', label: 'Assignments', icon: <IconId />, permission: 'AssignmentView' },
  { to: '/staff/facilities', label: 'Facilities', icon: <IconPacket />, permission: 'FacilityView' },
  { to: '/staff/verification', label: 'Verification queue', icon: <IconQueue />, permission: 'VerificationView' },
  { to: '/staff/alerts', label: 'Alerts', icon: <IconBell />, permission: 'AlertView' },
  { to: '/staff/messages', label: 'Messages', icon: <IconMail />, permission: 'MessageView' },
  { to: '/staff/packets', label: 'Packets', icon: <IconPacket />, permission: 'PacketView' },
  { to: '/staff/reports', label: 'Reports', icon: <IconQueue />, permission: 'ReportExport' },
  { to: '/staff/integrations', label: 'Integrations', icon: <IconPacket />, permission: 'IntegrationView' },
  { to: '/staff/seats', label: 'Staff', icon: <IconSeat />, permission: 'StaffView' },
  { to: '/staff/settings/templates', label: 'Templates', icon: <IconGear />, permission: 'TemplateEdit' },
]

const CLINICIAN_NAV: NavItem[] = [
  { to: '/me', label: 'My credentials', icon: <IconId />, end: true },
  { to: '/me/settings', label: 'Settings', icon: <IconGear /> },
]

function SidebarShell({ home, items, role }: { home: string; items: NavItem[]; role?: string | null }) {
  const me = useMe()
  const { signOut } = useAuth()
  const navigate = useNavigate()
  const logout = () => {
    signOut()
    navigate('/login')
  }

  return (
    <div className="shell with-sidebar">
      <a className="skip-link" href="#main">
        Skip to content
      </a>
      <aside className="sidebar">
        <Brand to={home} />
        <nav className="sidenav" aria-label="Main">
          {items
            .filter((item) => !item.permission || can(me, item.permission))
            .map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end}>
                {item.icon}
                {item.label}
              </NavLink>
            ))}
        </nav>
        <div className="sidebar-foot">
          <div className="who">
            <strong>{me.displayName}</strong>
            {role && <span>{role}</span>}
          </div>
          <ThemeToggle />
          <button type="button" className="btn small" onClick={logout}>
            Sign out
          </button>
        </div>
      </aside>
      <div className="content">
        <main className="main" id="main">
          {/* A page's code loads on first visit. Suspending here keeps the sidebar on screen and shows the page's shape. */}
          <Suspense fallback={<PageSkeleton />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
      {DEMO_MODE ? <DemoGuide /> : null}
    </div>
  )
}

export function StaffShell() {
  const me = useMe()
  return <SidebarShell home="/staff" items={STAFF_NAV} role={me.seatRole ? `${me.seatRole} seat` : 'Staff'} />
}

export function ClinicianShell() {
  return <SidebarShell home="/me" items={CLINICIAN_NAV} role="Clinician" />
}

/** For the pages anyone can open: password reset, and the packet and referee links. */
export function PublicShell() {
  return (
    <div className="shell public">
      <a className="skip-link" href="#main">
        Skip to content
      </a>
      <header className="topbar">
        <Brand to="/" />
        <span className="spacer" />
        <ThemeToggle />
      </header>
      <main className="main" id="main">
        <Suspense fallback={<FormCardSkeleton width={560} fields={3} />}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  )
}

/**
 * The staff shell while a saved session is being checked with the API: the real sidebar frame (brand, theme and sign-out
 * are static) with shimmering navigation and name, beside a page-shaped skeleton. It stands in for either role, since
 * the role is not known yet.
 */
export function AppShellSkeleton({ label = 'Signing you in' }: { label?: string }) {
  return (
    <SkeletonRegion label={label}>
      <div className="shell with-sidebar">
        <aside className="sidebar">
          <span className="brand">
            <Seal size={28} />
            Credential Vault
          </span>
          <div className="sk-nav">
            {[7, 9.5, 6, 8.5, 5].map((width, i) => (
              <div className="sk-cell" key={i}>
                <Skeleton circle w={18} h={18} />
                <Skeleton w={`${width}rem`} />
              </div>
            ))}
          </div>
          <div className="sidebar-foot">
            <div className="sk-who">
              <Skeleton w="7rem" />
              <Skeleton small w="4.5rem" />
            </div>
          </div>
        </aside>
        <div className="content">
          <main className="main">
            <PageSkeleton />
          </main>
        </div>
      </div>
    </SkeletonRegion>
  )
}
