import { useEffect, useRef } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as api from './api'
import type {
  AcceptExtractionWrite,
  AssignChecklistWrite,
  ChecklistAnswer,
  SaveAttestationTemplateWrite,
  SignWrite,
  AlertQuery,
  CreateScreeningOrderWrite,
  SaveHealthItemTypeWrite,
  InsightQuery,
  InsightTrendQuery,
  AssignmentQuery,
  BuildAssignmentPacketWrite,
  CreateAssignmentWrite,
  CreateFacilityWrite,
  CreateRequirementSetWrite,
  FacilityQuery,
  RequirementSetQuery,
  UpdateAssignmentWrite,
  UpdateFacilityWrite,
  UpdateRequirementSetWrite,
  ClinicianQuery,
  ReportExportQuery,
  CreateClinicianWrite,
  CreateMessageWrite,
  CreateCredentialWrite,
  CreatePacketWrite,
  CreateReferenceRequestWrite,
  CreateStaffUserWrite,
  CredentialQuery,
  MessageQuery,
  PreviewMessageTemplateWrite,
  RecordManualExclusionWrite,
  RecordVerificationWrite,
  SubmitReferenceWrite,
  UpdateClinicianWrite,
  UpdateContactPreferenceWrite,
  UpdateMessageTemplateWrite,
  UpdateCredentialWrite,
  UpdateStaffUserWrite,
  VerificationQueueQuery,
} from './types'

/**
 * The single data-access layer (standard section 26): components never call `fetch` and never copy server data into
 * state. Every key is built here, and every mutation invalidates the keys it can change.
 */
export const queryKeys = {
  brands: ['brands'] as const,
  compactJurisdictions: ['compact-jurisdictions'] as const,
  healthItemTypes: ['health-item-types'] as const,
  screening: (clinicianId: string) => ['screening', clinicianId] as const,
  checklists: (clinicianId: string) => ['checklists', clinicianId] as const,
  checklist: (id: string) => ['checklist', id] as const,
  checklistTemplates: ['checklist-templates'] as const,
  integrationStatus: ['integration'] as const,
  partnerKeys: ['partner-keys'] as const,
  vms: (assignmentId: string) => ['vms', assignmentId] as const,
  clinicianIntegration: (clinicianId: string) => ['integration', 'clinician', clinicianId] as const,
  attestations: (clinicianId: string) => ['attestations', clinicianId] as const,
  attestationTemplates: ['attestation-templates'] as const,
  fcra: (clinicianId: string) => ['fcra', clinicianId] as const,
  extraction: (documentId: string) => ['extraction', documentId] as const,
  screeningAll: ['screening'] as const,
  clinicians: (query: ClinicianQuery) => ['clinicians', 'list', query] as const,
  cliniciansAll: ['clinicians'] as const,
  clinician: (id: string) => ['clinicians', 'one', id] as const,
  credentials: (query: CredentialQuery) => ['credentials', 'list', query] as const,
  credentialsAll: ['credentials'] as const,
  documents: (clinicianId: string) => ['documents', clinicianId] as const,
  queue: (query: VerificationQueueQuery) => ['verification', 'queue', query] as const,
  verificationAll: ['verification'] as const,
  history: (credentialId: string) => ['verification', 'history', credentialId] as const,
  exclusions: (clinicianId: string) => ['exclusions', clinicianId] as const,
  alerts: (query: AlertQuery) => ['alerts', query] as const,
  alertsAll: ['alerts'] as const,
  references: (clinicianId: string) => ['references', clinicianId] as const,
  staff: ['staff'] as const,
  packets: (clinicianId: string) => ['packets', clinicianId] as const,
  packetAccess: (packetId: string) => ['packets', 'access', packetId] as const,
  messages: (query: MessageQuery) => ['messages', 'list', query] as const,
  messagesAll: ['messages'] as const,
  messageCounts: ['messages', 'counts'] as const,
  templates: ['message-templates'] as const,
  contactPreference: (clinicianId: string) => ['contact-preference', clinicianId] as const,
  facilities: (query: FacilityQuery) => ['facilities', 'list', query] as const,
  facility: (id: string) => ['facilities', 'one', id] as const,
  facilitiesAll: ['facilities'] as const,
  requirementSets: (query: RequirementSetQuery) => ['requirement-sets', 'list', query] as const,
  requirementSet: (id: string) => ['requirement-sets', 'one', id] as const,
  requirementSetsAll: ['requirement-sets'] as const,
  assignments: (query: AssignmentQuery) => ['assignments', 'list', query] as const,
  assignment: (id: string) => ['assignments', 'one', id] as const,
  assignmentsAll: ['assignments'] as const,
  clinicianFile: (id: string, daysAgo: number) => ['clinician-file', id, daysAgo] as const,
  insightSummary: (query: InsightQuery) => ['insight', 'summary', query] as const,
  insightTrend: (query: InsightTrendQuery) => ['insight', 'trend', query] as const,
  insightAtRisk: (query: InsightQuery) => ['insight', 'at-risk', query] as const,
}

// ---- reads ------------------------------------------------------------------------------------------------------

export const useStaff = () => useQuery({ queryKey: queryKeys.staff, queryFn: api.fetchStaff })

/** The Nurse Licensure Compact member list; it changes a few times a year, so it is cached for a long while. */
export const useCompactJurisdictions = () =>
  useQuery({ queryKey: queryKeys.compactJurisdictions, queryFn: api.fetchCompactJurisdictions, staleTime: 60 * 60_000 })

export const useBrands = () => useQuery({ queryKey: queryKeys.brands, queryFn: api.fetchBrands, staleTime: 5 * 60_000 })

export const useClinicians = (query: ClinicianQuery) =>
  useQuery({ queryKey: queryKeys.clinicians(query), queryFn: () => api.fetchClinicians(query), placeholderData: keepPreviousData })

export const useClinician = (id: string) =>
  useQuery({ queryKey: queryKeys.clinician(id), queryFn: () => api.fetchClinician(id) })

export const useCredentials = (query: CredentialQuery, enabled = true) =>
  useQuery({
    queryKey: queryKeys.credentials(query),
    queryFn: () => api.fetchCredentials(query),
    placeholderData: keepPreviousData,
    enabled,
  })

export const useDocuments = (clinicianId: string) =>
  useQuery({ queryKey: queryKeys.documents(clinicianId), queryFn: () => api.fetchDocuments(clinicianId) })

export const useVerificationQueue = (query: VerificationQueueQuery, enabled = true) =>
  useQuery({
    queryKey: queryKeys.queue(query),
    queryFn: () => api.fetchVerificationQueue(query),
    placeholderData: keepPreviousData,
    enabled,
  })

export const useVerificationHistory = (credentialId: string) =>
  useQuery({ queryKey: queryKeys.history(credentialId), queryFn: () => api.fetchVerificationHistory(credentialId) })

export const useExclusionChecks = (clinicianId: string, enabled = true) =>
  useQuery({ queryKey: queryKeys.exclusions(clinicianId), queryFn: () => api.fetchExclusionChecks(clinicianId), enabled })

export const useAlerts = (query: AlertQuery, enabled = true) =>
  useQuery({ queryKey: queryKeys.alerts(query), queryFn: () => api.fetchAlerts(query), placeholderData: keepPreviousData, enabled })

export const useReferences = (clinicianId: string, enabled = true) =>
  useQuery({ queryKey: queryKeys.references(clinicianId), queryFn: () => api.fetchReferences(clinicianId), enabled })

export const usePackets = (clinicianId: string, enabled = true) =>
  useQuery({ queryKey: queryKeys.packets(clinicianId), queryFn: () => api.fetchPackets(clinicianId), enabled })

export const usePacketAccess = (packetId: string, enabled: boolean) =>
  useQuery({ queryKey: queryKeys.packetAccess(packetId), queryFn: () => api.fetchPacketAccess(packetId), enabled })

/** Anonymous pages: no retry (a wrong link stays wrong) and no refetch on focus (each fetch is a logged view). */
export const usePublicPacket = (token: string) =>
  useQuery({
    queryKey: ['public-packet', token],
    queryFn: () => api.fetchPublicPacket(token),
    retry: false,
    refetchOnWindowFocus: false,
    staleTime: Infinity,
  })

export const useReferenceForm = (token: string) =>
  useQuery({
    queryKey: ['reference-form', token],
    queryFn: () => api.fetchReferenceForm(token),
    retry: false,
    refetchOnWindowFocus: false,
    staleTime: Infinity,
  })

/** Messages are sent and delivered in the background, so a list that is on screen refreshes itself every 15 seconds. */
export const useMessages = (query: MessageQuery, enabled = true) =>
  useQuery({
    queryKey: queryKeys.messages(query),
    queryFn: () => api.fetchMessages(query),
    placeholderData: keepPreviousData,
    refetchInterval: 15_000,
    enabled,
  })

export const useMessageCounts = () =>
  useQuery({ queryKey: queryKeys.messageCounts, queryFn: api.fetchMessageCounts, refetchInterval: 15_000 })

export const useMessageTemplates = () => useQuery({ queryKey: queryKeys.templates, queryFn: api.fetchMessageTemplates })

export const useContactPreference = (clinicianId: string) =>
  useQuery({ queryKey: queryKeys.contactPreference(clinicianId), queryFn: () => api.fetchContactPreference(clinicianId) })

// ---- writes -----------------------------------------------------------------------------------------------------

export function useCreateClinician() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateClinicianWrite) => api.createClinician(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.cliniciansAll }),
  })
}

export function useUpdateClinician() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateClinicianWrite) => api.updateClinician(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.cliniciansAll }),
  })
}

export function useCreateCredential() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateCredentialWrite) => api.createCredential(model),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.credentialsAll }), client.invalidateQueries({ queryKey: queryKeys.verificationAll })]),
  })
}

export function useUpdateCredential() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateCredentialWrite) => api.updateCredential(model),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.credentialsAll }), client.invalidateQueries({ queryKey: queryKeys.verificationAll })]),
  })
}

export function useDeleteCredential() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.deleteCredential(id),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.credentialsAll }), client.invalidateQueries({ queryKey: queryKeys.verificationAll })]),
  })
}

export function useUploadDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (v: { clinicianId: string; file: File; credentialId?: string | null }) =>
      api.uploadDocument(v.clinicianId, v.file, v.credentialId),
    onSuccess: (_doc, v) => client.invalidateQueries({ queryKey: queryKeys.documents(v.clinicianId) }),
  })
}

export function useDeleteDocument(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.deleteDocument(id),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.documents(clinicianId) }),
  })
}

/** A verification changes the credential's status, the queue, the history and possibly raises alerts. */
function useVerificationInvalidation() {
  const client = useQueryClient()
  return () =>
    Promise.all([
      client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
      client.invalidateQueries({ queryKey: queryKeys.verificationAll }),
      client.invalidateQueries({ queryKey: queryKeys.alertsAll }),
    ])
}

export function useRecordVerification() {
  const invalidate = useVerificationInvalidation()
  return useMutation({ mutationFn: (model: RecordVerificationWrite) => api.recordVerification(model), onSuccess: invalidate })
}

export function useRunAutomaticCheck() {
  const invalidate = useVerificationInvalidation()
  return useMutation({ mutationFn: (credentialId: string) => api.runAutomaticCheck(credentialId), onSuccess: invalidate })
}

export function useRunExclusionCheck() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (clinicianId: string) => api.runExclusionCheck(clinicianId),
    onSuccess: (_result, clinicianId) =>
      Promise.all([
        client.invalidateQueries({ queryKey: queryKeys.exclusions(clinicianId) }),
        client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
        client.invalidateQueries({ queryKey: queryKeys.alertsAll }),
      ]),
  })
}

export function useRecordManualExclusion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: RecordManualExclusionWrite) => api.recordManualExclusion(model),
    onSuccess: (_row, model) =>
      Promise.all([
        client.invalidateQueries({ queryKey: queryKeys.exclusions(model.clinicianId) }),
        client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
        client.invalidateQueries({ queryKey: queryKeys.alertsAll }),
      ]),
  })
}

export function useAcknowledgeAlert() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.acknowledgeAlert(id),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.alertsAll }),
  })
}

export function useRequestReference() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateReferenceRequestWrite) => api.requestReference(model),
    onSuccess: (_row, model) => client.invalidateQueries({ queryKey: queryKeys.references(model.clinicianId) }),
  })
}

export function useVerifyReference(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.verifyReference(id),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.references(clinicianId) }),
  })
}

export function useSubmitReference() {
  return useMutation({ mutationFn: (model: SubmitReferenceWrite) => api.submitReference(model) })
}

export function useCreatePacket() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreatePacketWrite) => api.createPacket(model),
    onSuccess: (_created, model) => client.invalidateQueries({ queryKey: queryKeys.packets(model.clinicianId) }),
  })
}

export function useRevokePacket(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (packetId: string) => api.revokePacket(packetId),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.packets(clinicianId) }),
  })
}

export function useCreateStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateStaffUserWrite) => api.createStaff(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.staff }),
  })
}

export function useUpdateStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateStaffUserWrite) => api.updateStaff(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.staff }),
  })
}

export function useStaffSetupLink() {
  return useMutation({ mutationFn: (staffUserId: string) => api.createStaffSetupLink(staffUserId) })
}

export function useSendMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateMessageWrite) => api.sendMessage(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.messagesAll }),
  })
}

export function useUpdateMessageTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateMessageTemplateWrite) => api.updateMessageTemplate(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.templates }),
  })
}

export function usePreviewMessageTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: PreviewMessageTemplateWrite) => api.previewMessageTemplate(model),
    onSuccess: (_preview, model) => (model.sendToMe ? client.invalidateQueries({ queryKey: queryKeys.messagesAll }) : undefined),
  })
}

export function useUpdateContactPreference() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateContactPreferenceWrite) => api.updateContactPreference(model),
    onSuccess: (_row, model) => client.invalidateQueries({ queryKey: queryKeys.contactPreference(model.clinicianId) }),
  })
}

// ---- facilities, requirement sets, assignments -----------------------------------------------------------------

export const useFacilities = (query: FacilityQuery, enabled = true) =>
  useQuery({ queryKey: queryKeys.facilities(query), queryFn: () => api.fetchFacilities(query), placeholderData: keepPreviousData, enabled })

export const useFacility = (id: string) => useQuery({ queryKey: queryKeys.facility(id), queryFn: () => api.fetchFacility(id) })

export const useRequirementSets = (query: RequirementSetQuery, enabled = true) =>
  useQuery({ queryKey: queryKeys.requirementSets(query), queryFn: () => api.fetchRequirementSets(query), enabled })

export const useAssignments = (query: AssignmentQuery, enabled = true) =>
  useQuery({ queryKey: queryKeys.assignments(query), queryFn: () => api.fetchAssignments(query), placeholderData: keepPreviousData, enabled })

export const useAssignment = (id: string) => useQuery({ queryKey: queryKeys.assignment(id), queryFn: () => api.fetchAssignment(id) })

export function useCreateFacility() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateFacilityWrite) => api.createFacility(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.facilitiesAll }),
  })
}

export function useUpdateFacility() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateFacilityWrite) => api.updateFacility(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.facilitiesAll }),
  })
}

export function useCreateRequirementSet() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateRequirementSetWrite) => api.createRequirementSet(model),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: queryKeys.requirementSetsAll })
      void client.invalidateQueries({ queryKey: queryKeys.facilitiesAll })
    },
  })
}

/** A set change recomputes readiness of the assignments that use it, so those lists go stale too. */
export function useUpdateRequirementSet() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateRequirementSetWrite) => api.updateRequirementSet(model),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: queryKeys.requirementSetsAll })
      void client.invalidateQueries({ queryKey: queryKeys.assignmentsAll })
      void client.invalidateQueries({ queryKey: queryKeys.alertsAll })
    },
  })
}

export function useCreateAssignment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateAssignmentWrite) => api.createAssignment(model),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: queryKeys.assignmentsAll })
      void client.invalidateQueries({ queryKey: queryKeys.alertsAll })
    },
  })
}

export function useUpdateAssignment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: UpdateAssignmentWrite) => api.updateAssignment(model),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: queryKeys.assignmentsAll })
      void client.invalidateQueries({ queryKey: queryKeys.alertsAll })
    },
  })
}

export function useRequestMissingItems() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.requestMissingItems(id),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.messagesAll }),
  })
}

export function useBuildAssignmentPacket() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: BuildAssignmentPacketWrite) => api.buildAssignmentPacket(model),
    onSuccess: () => client.invalidateQueries({ queryKey: ['packets'] }),
  })
}

export const useInsightSummary = (query: InsightQuery) =>
  useQuery({ queryKey: queryKeys.insightSummary(query), queryFn: () => api.fetchInsightSummary(query), placeholderData: keepPreviousData })
export const useInsightTrend = (query: InsightTrendQuery) =>
  useQuery({ queryKey: queryKeys.insightTrend(query), queryFn: () => api.fetchInsightTrend(query), placeholderData: keepPreviousData })
export const useAtRisk = (query: InsightQuery) =>
  useQuery({ queryKey: queryKeys.insightAtRisk(query), queryFn: () => api.fetchAtRisk(query), placeholderData: keepPreviousData })

export const useReportExports = (query: ReportExportQuery, enabled = true) =>
  useQuery({ queryKey: ['report-exports', query], queryFn: () => api.fetchReportExports(query), enabled })

export const useClinicianFile = (clinicianId: string, daysAgo: number) =>
  useQuery({ queryKey: queryKeys.clinicianFile(clinicianId, daysAgo), queryFn: () => api.fetchClinicianFile(clinicianId, daysAgo) })

// ---- health items and screening ---------------------------------------------------------------------------------

export const useHealthItemTypes = () => useQuery({ queryKey: queryKeys.healthItemTypes, queryFn: api.fetchHealthItemTypes, staleTime: 5 * 60_000 })

export function useSaveHealthItemType() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: SaveHealthItemTypeWrite) => api.saveHealthItemType(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.healthItemTypes }),
  })
}

/** A clinician's screening orders. While one is open the list is asked again every few seconds, so its status moves on its own. */
export const useScreeningOrders = (clinicianId: string) =>
  useQuery({
    queryKey: queryKeys.screening(clinicianId),
    queryFn: () => api.fetchScreeningOrders(clinicianId),
    refetchInterval: (query) =>
      query.state.data?.items.some((o) => o.status === 'Ordered' || o.status === 'Invited' || o.status === 'InProgress') ? 4000 : false,
  })

/** What a finished order changes: the credential it wrote, the readiness of assignments and the clinician's status. */
const screeningChanged = (client: ReturnType<typeof useQueryClient>) =>
  Promise.all([
    client.invalidateQueries({ queryKey: queryKeys.screeningAll }),
    client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
    client.invalidateQueries({ queryKey: ['assignments'] }),
  ])

/**
 * An order finishing writes a credential and can close an assignment's gap, none of which the order list itself knows about.
 * When the number of open orders drops, the lists that changed are asked again.
 */
export function useRefreshWhenScreeningFinishes(orders: { status: string }[] | undefined) {
  const client = useQueryClient()
  const open = orders?.filter((o) => o.status === 'Ordered' || o.status === 'Invited' || o.status === 'InProgress').length
  const before = useRef<number | undefined>(undefined)
  useEffect(() => {
    if (before.current !== undefined && open !== undefined && open < before.current) void screeningChanged(client)
    before.current = open
  }, [open, client])
}

export function useCreateScreeningOrder() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: CreateScreeningOrderWrite) => api.createScreeningOrder(model),
    onSuccess: () => screeningChanged(client),
  })
}

export function useCancelScreeningOrder() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (screeningOrderId: string) => api.cancelScreeningOrder(screeningOrderId),
    onSuccess: () => screeningChanged(client),
  })
}

// ---- signatures, checklists and attestations --------------------------------------------------------------------

export const useFcraDisclosure = (clinicianId: string, enabled = true) =>
  useQuery({ queryKey: queryKeys.fcra(clinicianId), queryFn: () => api.fetchFcraDisclosure(clinicianId), enabled: enabled && !!clinicianId })

export function useSignFcraDisclosure(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: SignWrite) => api.signFcraDisclosure(model),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.fcra(clinicianId) }),
  })
}

export const useChecklists = (clinicianId: string) => useQuery({ queryKey: queryKeys.checklists(clinicianId), queryFn: () => api.fetchChecklists(clinicianId) })
export const useChecklist = (id: string) => useQuery({ queryKey: queryKeys.checklist(id), queryFn: () => api.fetchChecklist(id), enabled: !!id })
export const useChecklistTemplates = (enabled = true) =>
  useQuery({ queryKey: queryKeys.checklistTemplates, queryFn: api.fetchChecklistTemplates, staleTime: 5 * 60_000, enabled })

/** A checklist moving changes the list, the one checklist, and (on accept) the credentials and assignment readiness. */
const checklistChanged = (client: ReturnType<typeof useQueryClient>) =>
  Promise.all([
    client.invalidateQueries({ queryKey: ['checklists'] }),
    client.invalidateQueries({ queryKey: ['checklist'] }),
    client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
    client.invalidateQueries({ queryKey: ['assignments'] }),
  ])

export function useAssignChecklist() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (model: AssignChecklistWrite) => api.assignChecklist(model), onSuccess: () => checklistChanged(client) })
}

/** Autosave: updates the cached checklist in place so the page does not flicker, without refetching. */
export function useSaveChecklistAnswers(id: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (answers: ChecklistAnswer[]) => api.saveChecklistAnswers(id, answers),
    onSuccess: (saved) => {
      client.setQueryData(queryKeys.checklist(id), saved)
      void client.invalidateQueries({ queryKey: ['checklists'] })
    },
  })
}

export function useSubmitChecklist(id: string) {
  const client = useQueryClient()
  return useMutation({ mutationFn: (model: SignWrite) => api.submitChecklist(id, model), onSuccess: () => checklistChanged(client) })
}

export function useReviewChecklist(id: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: { accepted: boolean; note?: string | null }) => api.reviewChecklist(id, model),
    onSuccess: () => checklistChanged(client),
  })
}

export const useAttestations = (clinicianId: string) => useQuery({ queryKey: queryKeys.attestations(clinicianId), queryFn: () => api.fetchAttestations(clinicianId) })
export const useAttestationTemplates = (enabled = true) => useQuery({ queryKey: queryKeys.attestationTemplates, queryFn: api.fetchAttestationTemplates, enabled })

export function useSignAttestation(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (v: { attestationTemplateId: string; model: SignWrite }) => api.signAttestation(v.attestationTemplateId, v.model),
    onSuccess: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: queryKeys.attestations(clinicianId) }),
        client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
        client.invalidateQueries({ queryKey: ['assignments'] }),
      ]),
  })
}

export function useRequestAttestation(clinicianId: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (attestationTemplateId: string) => api.requestAttestation(clinicianId, attestationTemplateId),
    onSuccess: () => client.invalidateQueries({ queryKey: ['messages'] }),
  })
}

export function useSaveAttestationTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: SaveAttestationTemplateWrite) => api.saveAttestationTemplate(model),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.attestationTemplates }), client.invalidateQueries({ queryKey: ['attestations'] })]),
  })
}

// ---- document pre-fill -------------------------------------------------------------------------------------------

/** What was read from an uploaded file. A 404 (older upload) or 403 (a health record this seat may not see) is not retried: the person just types the values. */
export const useExtraction = (credentialDocumentId: string) =>
  useQuery({ queryKey: queryKeys.extraction(credentialDocumentId), queryFn: () => api.fetchExtraction(credentialDocumentId), retry: false, staleTime: Infinity })

/** Accepting writes a credential (Unverified), so the credential lists, documents and assignment readiness are asked again. */
export function useAcceptExtraction() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (model: AcceptExtractionWrite) => api.acceptExtraction(model),
    onSuccess: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: queryKeys.credentialsAll }),
        client.invalidateQueries({ queryKey: ['documents'] }),
        client.invalidateQueries({ queryKey: ['assignments'] }),
        client.invalidateQueries({ queryKey: ['extraction'] }),
      ]),
  })
}

export function useDismissExtraction() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: string) => api.dismissExtraction(id), onSuccess: () => client.invalidateQueries({ queryKey: ['extraction'] }) })
}

// ---- integrations -----------------------------------------------------------------------------------------------

/** The integrations page; refreshes every 15 seconds so activity and VMS status move by themselves. */
export const useIntegrationStatus = () => useQuery({ queryKey: queryKeys.integrationStatus, queryFn: api.fetchIntegrationStatus, refetchInterval: 15_000 })

export const useClinicianIntegration = (clinicianId: string, enabled = true) =>
  useQuery({ queryKey: queryKeys.clinicianIntegration(clinicianId), queryFn: () => api.fetchClinicianIntegration(clinicianId), enabled: enabled && !!clinicianId, retry: false })

export function usePushHirehub() {
  const client = useQueryClient()
  return useMutation({ mutationFn: () => api.pushHirehubNow(), onSuccess: () => client.invalidateQueries({ queryKey: ['integration'] }) })
}

export const usePartnerKeys = () => useQuery({ queryKey: queryKeys.partnerKeys, queryFn: api.fetchPartnerKeys })

export function useIssuePartnerKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (name: string) => api.issuePartnerKey(name),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.partnerKeys }), client.invalidateQueries({ queryKey: ['integration'] })]),
  })
}

export function useRevokePartnerKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api.revokePartnerKey(id),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: queryKeys.partnerKeys }), client.invalidateQueries({ queryKey: ['integration'] })]),
  })
}

// ---- vendor management system submissions -----------------------------------------------------------------------

/** A submission is Submitted until the facility's system answers (about 30 seconds in the demonstration), so poll while one is open. */
export const useVmsSubmissions = (assignmentId: string, enabled = true) =>
  useQuery({
    queryKey: queryKeys.vms(assignmentId),
    queryFn: () => api.fetchVmsSubmissions(assignmentId),
    enabled: enabled && !!assignmentId,
    refetchInterval: (query) => ((query.state.data?.items ?? []).some((s) => s.status === 'Submitted') ? 4000 : false),
  })

export function useSubmitToVms() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (assignmentId: string) => api.submitToVms(assignmentId),
    onSuccess: (_data, assignmentId) =>
      Promise.all([
        client.invalidateQueries({ queryKey: queryKeys.vms(assignmentId) }),
        client.invalidateQueries({ queryKey: ['integration'] }),
        client.invalidateQueries({ queryKey: ['packets'] }),
      ]),
  })
}
