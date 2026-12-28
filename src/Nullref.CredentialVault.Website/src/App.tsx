import { Suspense, lazy } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from './auth/auth'
import { homePath } from './lib/permissions'
import { RequireClinician, RequirePermission, RequireStaff } from './auth/guards'
import { BootSplash } from './components/PageSkeletons'
import { AppShellSkeleton, ClinicianShell, PublicShell, StaffShell } from './components/Shells'

// Every route is lazy-loaded (standard section 26), so each page is its own chunk.
const HomePage = lazy(() => import('./pages/HomePage'))
const LoginPage = lazy(() => import('./pages/LoginPage'))
const ForgotPasswordPage = lazy(() => import('./pages/PasswordPages').then((m) => ({ default: m.ForgotPasswordPage })))
const ResetPasswordPage = lazy(() => import('./pages/PasswordPages').then((m) => ({ default: m.ResetPasswordPage })))
const PublicPacketPage = lazy(() => import('./pages/PublicPacketPage'))
const RefereeFormPage = lazy(() => import('./pages/RefereeFormPage'))
const NotFoundPage = lazy(() => import('./pages/NotFoundPage'))

const DashboardPage = lazy(() => import('./pages/staff/DashboardPage'))
const CliniciansPage = lazy(() => import('./pages/staff/CliniciansPage'))
const ClinicianDetailPage = lazy(() => import('./pages/staff/ClinicianDetailPage'))
const VerificationQueuePage = lazy(() => import('./pages/staff/VerificationQueuePage'))
const FeaturesPage = lazy(() => import('./pages/FeaturesPage'))
const RoiPage = lazy(() => import('./pages/RoiPage'))
const StaffRoiPage = lazy(() => import('./pages/staff/RoiPage'))
const ReportsPage = lazy(() => import('./pages/staff/ReportsPage'))
const InsightsPage = lazy(() => import('./pages/staff/InsightsPage'))
const AssignmentsPage = lazy(() => import('./pages/staff/AssignmentsPage'))
const AssignmentPage = lazy(() => import('./pages/staff/AssignmentPage'))
const FacilitiesPage = lazy(() => import('./pages/staff/FacilitiesPage'))
const FacilityPage = lazy(() => import('./pages/staff/FacilityPage'))
const AlertsPage = lazy(() => import('./pages/staff/AlertsPage'))
const MessagesPage = lazy(() => import('./pages/staff/MessagesPage'))
const TemplatesPage = lazy(() => import('./pages/staff/TemplatesPage'))
const HealthItemTypesPage = lazy(() => import('./pages/staff/HealthItemTypesPage'))
const AttestationTemplatesPage = lazy(() => import('./pages/staff/AttestationTemplatesPage'))
const IntegrationsPage = lazy(() => import('./pages/staff/IntegrationsPage'))
const ChecklistPage = lazy(() => import('./pages/clinician/ChecklistPage'))
const SettingsPage = lazy(() => import('./pages/clinician/SettingsPage'))
const PacketBuilderPage = lazy(() => import('./pages/staff/PacketBuilderPage'))
const StaffPage = lazy(() => import('./pages/staff/StaffPage'))
const MyCredentialsPage = lazy(() => import('./pages/clinician/MyCredentialsPage'))

/** `/` is the public front door for a visitor, and sends each kind of login to its own home. */
function Home() {
  const { state } = useAuth()
  if (state.status === 'loading') return <AppShellSkeleton />
  if (state.status === 'anonymous') return <HomePage />
  return <Navigate to={homePath(state.me)} replace />
}

export function App() {
  return (
    <Suspense fallback={<BootSplash />}>
      <Routes>
        <Route path="/" element={<Home />} />

        {/* Public: no session needed. The packet and referee links are secrets in the path. */}
        <Route path="/login" element={<LoginPage />} />
        <Route element={<PublicShell />}>
          <Route path="/features" element={<FeaturesPage />} />
          <Route path="/roi" element={<RoiPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
          <Route path="/p/:token" element={<PublicPacketPage />} />
          <Route path="/r/:token" element={<RefereeFormPage />} />
        </Route>

        {/* Staff: a seat. Each page names the permission it needs and the nav hides what the seat cannot use. */}
        <Route element={<RequireStaff />}>
          <Route element={<StaffShell />}>
            <Route path="/staff" element={<DashboardPage />} />
            <Route element={<RequirePermission permission="ClinicianView" />}>
              <Route path="/staff/clinicians" element={<CliniciansPage />} />
              <Route path="/staff/clinicians/:clinicianId" element={<ClinicianDetailPage />} />
            </Route>
            <Route element={<RequirePermission permission="VerificationView" />}>
              <Route path="/staff/verification" element={<VerificationQueuePage />} />
            </Route>
            <Route element={<RequirePermission permission="InsightsView" />}>
              <Route path="/staff/insights" element={<InsightsPage />} />
              <Route path="/staff/insights/roi" element={<StaffRoiPage />} />
            </Route>
            <Route element={<RequirePermission permission="ReportExport" />}>
              <Route path="/staff/reports" element={<ReportsPage />} />
            </Route>
            <Route element={<RequirePermission permission="AssignmentView" />}>
              <Route path="/staff/assignments" element={<AssignmentsPage />} />
              <Route path="/staff/assignments/:assignmentId" element={<AssignmentPage />} />
            </Route>
            <Route element={<RequirePermission permission="FacilityView" />}>
              <Route path="/staff/facilities" element={<FacilitiesPage />} />
              <Route path="/staff/facilities/:facilityId" element={<FacilityPage />} />
            </Route>
            <Route element={<RequirePermission permission="AlertView" />}>
              <Route path="/staff/alerts" element={<AlertsPage />} />
            </Route>
            <Route element={<RequirePermission permission="IntegrationView" />}>
              <Route path="/staff/integrations" element={<IntegrationsPage />} />
            </Route>
            <Route element={<RequirePermission permission="MessageView" />}>
              <Route path="/staff/messages" element={<MessagesPage />} />
            </Route>
            <Route element={<RequirePermission permission="TemplateEdit" />}>
              <Route path="/staff/settings/templates" element={<TemplatesPage />} />
              <Route path="/staff/settings/health-items" element={<HealthItemTypesPage />} />
              <Route path="/staff/settings/attestations" element={<AttestationTemplatesPage />} />
            </Route>
            <Route element={<RequirePermission permission="PacketView" />}>
              <Route path="/staff/packets" element={<PacketBuilderPage />} />
            </Route>
            <Route element={<RequirePermission permission="StaffView" />}>
              <Route path="/staff/seats" element={<StaffPage />} />
            </Route>
          </Route>
        </Route>

        {/* Clinician: their own record only. */}
        <Route element={<RequireClinician />}>
          <Route element={<ClinicianShell />}>
            <Route path="/me" element={<MyCredentialsPage />} />
            <Route path="/me/settings" element={<SettingsPage />} />
            <Route path="/me/checklists/:checklistAssignmentId" element={<ChecklistPage />} />
          </Route>
        </Route>

        <Route element={<PublicShell />}>
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </Suspense>
  )
}
