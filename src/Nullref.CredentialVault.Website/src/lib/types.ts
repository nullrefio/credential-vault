/**
 * Wire types for the Credential Vault API.
 *
 * Aliases of the generated schema (`api-schema.d.ts`, made by `npm run generate:api` from the committed
 * `openapi.json`; standards section 26). Never hand-write a wire shape: regenerate. `npm run check:api` fails on drift.
 * The names below are the ones the components already use; each maps to one C# model.
 *
 * Wire conventions: enums travel as their names; `LocalDate` is `YYYY-MM-DD`; `LocalDateTime` is `YYYY-MM-DDTHH:mm:ss`
 * (no zone, UTC by convention); optional C# properties are `field?: T | null`.
 */

import type { components } from './api-schema'

type Schemas = components['schemas']

// ---- enums (names on the wire) ----------------------------------------------------------------------------------

export type CredentialType = Schemas['CredentialTypeConstants']
export type CredentialStatus = Schemas['CredentialStatusConstants']
export type VerificationStatus = Schemas['VerificationStatusConstants']
export type VerificationSource = Schemas['VerificationSourceConstants']
export type ExclusionOutcome = Schemas['ExclusionOutcomeConstants']
export type ReferenceStatus = Schemas['ReferenceStatusConstants']
export type AlertType = Schemas['AlertTypeConstants']
export type StaffRole = Schemas['StaffRoleConstants']
export type Permission = Schemas['PermissionConstants']
export type MessageChannel = Schemas['MessageChannelConstants']
export type MessageStatus = Schemas['MessageStatusConstants']
export type MessageKind = Schemas['MessageKindConstants']
export type MessageOutcome = Schemas['MessageOutcomeConstants']
export type AssignmentStatus = Schemas['AssignmentStatusConstants']
export type ReadinessStatus = Schemas['ReadinessStatusConstants']
export type GapKind = Schemas['GapKindConstants']
export type VmsKind = Schemas['VmsKindConstants']

// ---- envelopes (generic, so the generated per-type envelopes cannot be aliased) --------------------------------

/** `PaginatedResponseModel<T>`. */
export interface Paged<T> {
  items: T[]
  pageNumber: number
  pageSize: number
  totalItems: number
  totalPages: number
}

/** `ListItemsModel<T>`: an unpaged list. It has no total. */
export interface Listed<T> {
  items: T[]
}

// ---- models -----------------------------------------------------------------------------------------------------

export type TokenResult = Schemas['TokenResultModel']
export type CurrentUser = Schemas['CurrentUserModel']
export type Brand = Schemas['BrandModel']
export type CompactJurisdiction = Schemas['CompactJurisdictionModel']
export type Clinician = Schemas['ClinicianModel']
export type CreateClinicianWrite = Schemas['CreateClinicianModel']
export type UpdateClinicianWrite = Schemas['UpdateClinicianModel']
export type HealthResult = Schemas['HealthResultConstants']
export type HealthValidityKind = Schemas['HealthValidityKindConstants']
export type HealthItemType = Schemas['HealthItemTypeModel']
export type SaveHealthItemTypeWrite = Schemas['SaveHealthItemTypeModel']
export type ScreeningKind = Schemas['ScreeningKindConstants']
export type ScreeningStatus = Schemas['ScreeningStatusConstants']
export type ScreeningOrder = Schemas['ScreeningOrderModel']
export type CreateScreeningOrderWrite = Schemas['CreateScreeningOrderModel']
export type Credential = Schemas['CredentialModel']
export type CreateCredentialWrite = Schemas['CreateCredentialModel']
export type UpdateCredentialWrite = Schemas['UpdateCredentialModel']
export type CredentialDocument = Schemas['CredentialDocumentModel']
export type Verification = Schemas['VerificationModel']
export type RecordVerificationWrite = Schemas['RecordVerificationModel']
export type AutomaticCheckResult = Schemas['AutomaticCheckResultModel']
export type VerificationQueueItem = Schemas['VerificationQueueItemModel']
export type ExclusionCheck = Schemas['ExclusionCheckModel']
export type ExclusionRunResult = Schemas['ExclusionRunResultModel']
export type RecordManualExclusionWrite = Schemas['RecordManualExclusionModel']
export type Alert = Schemas['AlertModel']
export type ReferenceResponse = Schemas['ReferenceResponseModel']
export type ReferenceRequest = Schemas['ReferenceRequestModel']
export type CreateReferenceRequestWrite = Schemas['CreateReferenceRequestModel']
export type ReferenceForm = Schemas['ReferenceFormModel']
export type SubmitReferenceWrite = Schemas['SubmitReferenceModel']
export type StaffUser = Schemas['StaffUserModel']
export type StaffSetupLink = Schemas['StaffSetupLinkModel']
export type CreateStaffUserWrite = Schemas['CreateStaffUserModel']
export type UpdateStaffUserWrite = Schemas['UpdateStaffUserModel']
export type Packet = Schemas['PacketModel']
export type CreatedPacket = Schemas['CreatedPacketModel']
export type CreatePacketWrite = Schemas['CreatePacketModel']
export type PacketAccess = Schemas['PacketAccessModel']
export type PublicPacketDocument = Schemas['PublicPacketDocumentModel']
export type PublicPacketItem = Schemas['PublicPacketItemModel']
export type PublicPacket = Schemas['PublicPacketModel']
export type Message = Schemas['MessageModel']
export type MessageCounts = Schemas['MessageCountsModel']
export type CreateMessageWrite = Schemas['CreateMessageModel']
export type MessageSendResult = Schemas['MessageSendResultModel']
export type MessageSendChannel = Schemas['MessageSendChannelModel']
export type MessageTemplate = Schemas['MessageTemplateModel']
export type UpdateMessageTemplateWrite = Schemas['UpdateMessageTemplateModel']
export type PreviewMessageTemplateWrite = Schemas['PreviewMessageTemplateModel']
export type MessagePreview = Schemas['MessagePreviewModel']
export type ContactPreference = Schemas['ContactPreferenceModel']
export type UpdateContactPreferenceWrite = Schemas['UpdateContactPreferenceModel']
export type Facility = Schemas['FacilityModel']
export type CreateFacilityWrite = Schemas['CreateFacilityModel']
export type UpdateFacilityWrite = Schemas['UpdateFacilityModel']
export type RequirementSet = Schemas['RequirementSetModel']
export type RequirementItem = Schemas['RequirementItemModel']
export type RequirementItemInput = Schemas['RequirementItemInputModel']
export type CreateRequirementSetWrite = Schemas['CreateRequirementSetModel']
export type UpdateRequirementSetWrite = Schemas['UpdateRequirementSetModel']
export type Assignment = Schemas['AssignmentModel']
export type AssignmentChecklistItem = Schemas['AssignmentChecklistItemModel']
export type CreateAssignmentWrite = Schemas['CreateAssignmentModel']
export type UpdateAssignmentWrite = Schemas['UpdateAssignmentModel']
export type BuildAssignmentPacketWrite = Schemas['BuildAssignmentPacketModel']

// ---- query strings (hand-written in every client: the contract lists them as PascalCase parameters) --------------

export interface PagingQuery {
  pageNumber?: number
  pageSize?: number
  /** `field,direction`, e.g. `expiryDate,asc`. */
  order?: string
  search?: string
}

export interface ClinicianQuery extends PagingQuery {
  brandFilter?: string[]
  isActiveFilter?: boolean
}

export interface CredentialQuery extends PagingQuery {
  clinicianFilter?: string
  typeFilter?: CredentialType[]
  statusFilter?: CredentialStatus[]
  expiringWithinDays?: number
}

export interface VerificationQueueQuery extends PagingQuery {
  typeFilter?: CredentialType[]
  statusFilter?: CredentialStatus[]
}

export interface AlertQuery extends PagingQuery {
  includeAcknowledged?: boolean
  typeFilter?: AlertType[]
  clinicianId?: string
}

export interface MessageQuery extends PagingQuery {
  clinicianId?: string
  channel?: MessageChannel
  statusFilter?: MessageStatus[]
  kind?: MessageKind
  relatedEntityType?: string
  relatedEntityId?: string
}

export interface FacilityQuery extends PagingQuery {
  isActiveFilter?: boolean
}

export interface RequirementSetQuery extends PagingQuery {
  facilityId?: string
  libraryFilter?: boolean
  isActiveFilter?: boolean
}

export interface AssignmentQuery extends PagingQuery {
  clinicianId?: string
  facilityId?: string
  statusFilter?: AssignmentStatus[]
  readinessFilter?: ReadinessStatus[]
  startsWithinDays?: number
  includeChecklist?: boolean
}

export type InsightSummary = Schemas['InsightSummaryModel']
export type InsightMetric = Schemas['InsightMetricModel']
export type InsightTrend = Schemas['InsightTrendModel']
export type InsightPoint = Schemas['InsightPointModel']
export type AtRiskPlacement = Schemas['AtRiskPlacementModel']

export interface InsightQuery {
  days?: number
  brandId?: string
}

export interface InsightTrendQuery {
  key: string
  weeks?: number
  brandId?: string
}

export type ReportExport = Schemas['ReportExportModel']
export interface ReportExportQuery extends PagingQuery {
  reportKey?: string
}

export type ClinicianFile = Schemas['ClinicianFileModel']
export type FileCredential = Schemas['FileCredentialModel']
export type FileVerification = Schemas['FileVerificationModel']

// ---- signatures, checklists and attestations --------------------------------------------------------------------

export type ChecklistStatus = Schemas['ChecklistStatusConstants']
export type ChecklistTemplate = Schemas['ChecklistTemplateModel']
export type ChecklistAssignment = Schemas['ChecklistAssignmentModel']
export type ChecklistSection = Schemas['ChecklistSectionModel']
export type ChecklistAnswer = Schemas['ChecklistAnswerModel']
export type AssignChecklistWrite = Schemas['AssignChecklistModel']
export type SubmitChecklistWrite = Schemas['SubmitChecklistModel']
export type ReviewChecklistWrite = Schemas['ReviewChecklistModel']
export type AttestationTemplate = Schemas['AttestationTemplateModel']
export type ClinicianAttestation = Schemas['ClinicianAttestationModel']
export type SaveAttestationTemplateWrite = Schemas['SaveAttestationTemplateModel']
export type SignWrite = Schemas['SignModel']
export type FcraDisclosure = Schemas['FcraDisclosureModel']
export type SignatureRecord = Schemas['SignatureModel']

// ---- document pre-fill -------------------------------------------------------------------------------------------

export type Extraction = Schemas['ExtractionModel']
export type ExtractionField = Schemas['ExtractionFieldModel']
export type AcceptExtractionWrite = Omit<Schemas['AcceptExtractionModel'], 'credentialDocumentId'> & { credentialDocumentId: string }

// ---- integrations ------------------------------------------------------------------------------------------------

export type IntegrationStatus = Schemas['IntegrationStatusModel']
export type IntegrationCard = Schemas['IntegrationCardModel']
export type PushRun = Schemas['PushRunModel']
export type ClinicianIntegration = Schemas['ClinicianIntegrationModel']
export type PartnerKey = Schemas['PartnerKeyModel']
export type IssuedPartnerKey = Schemas['IssuedPartnerKeyModel']

export type VmsSubmission = Schemas['VmsSubmissionModel']
export type VmsStatus = Schemas['VmsStatusConstants']
