# SCHEMA.md

Generated from `Entity/*.cs` by reading property declarations; the entity files are the source of truth. Table and column names are snake_case by convention. Every table also has the `AuditableEntityBase` columns (`created_by`, `created_timestamp`, `modified_by`, `modified_timestamp`). All relationships are `Restrict`. Actor ids (`*_by_user_id`, `uploaded_by_user_id`, `user_id`) are bare Guids with no foreign key.

## `alert`

Expiring, expired, discrepancy or exclusion hit. DedupeKey stops a job raising the same alert twice.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `credential_id` | Guid? | indexed, nullable |
| `type` | AlertTypeConstants | indexed, AlertTypeConstants |
| `message` | string |  |
| `dedupe_key` | string | indexed |
| `raised_timestamp` | DateTime |  |
| `assigned_to_user_id` | Guid? | nullable |
| `acknowledged_by_user_id` | Guid? | nullable |
| `acknowledged_timestamp` | DateTime? | nullable |

## `assignment`

A clinician placed, or about to be placed, at a facility for a period.  is derived from the requirement set and the clinician's credentials and is set only by RecomputeAssignmentReadiness.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `facility_id` | Guid | indexed |
| `requirement_set_id` | Guid | indexed |
| `unit` | string? | nullable |
| `start_date` | DateTime | indexed |
| `end_date` | DateTime | indexed |
| `status` | AssignmentStatusConstants | indexed |
| `bill_rate_hourly` | decimal? | nullable |
| `hours_per_week` | decimal? | nullable |
| `cleared_timestamp` | DateTime? | nullable |
| `readiness_status` | ReadinessStatusConstants | indexed |
| `readiness_timestamp` | DateTime |  |

## `assignment_gap`

One unmet requirement on an assignment. Derived: rewritten whenever readiness is recomputed, so it is never edited by hand.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `assignment_id` | Guid | indexed |
| `requirement_item_id` | Guid |  |
| `kind` | GapKindConstants |  |
| `credential_id` | Guid? | nullable |
| `lapses_on` | DateTime? | nullable |

## `assignment_readiness_event`

Append-only: one row each time an assignment's readiness changes, written in the same save as the change. It is the record that tells how long clearance took and which placements were rescued.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `assignment_id` | Guid | indexed |
| `from_readiness` | ReadinessStatusConstants |  |
| `to_readiness` | ReadinessStatusConstants |  |
| `gap_summary` | string |  |
| `occurred_timestamp` | DateTime | indexed |

## `attestation_template`



| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | indexed |
| `body` | string |  |
| `version` | int |  |
| `requires_signature` | bool |  |
| `validity_months` | int? | nullable |
| `is_active` | bool | indexed |

## `brand`

Lookup: which agency brand a clinician came through. Seeded by the seed service, never by a migration.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | unique index |
| `is_active` | bool |  |

## `checklist_assignment`



| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `checklist_template_id` | Guid | indexed |
| `status` | ChecklistStatusConstants | indexed |
| `answers` | ChecklistAnswers? | nullable |
| `assigned_by_user_id` | Guid |  |
| `assigned_timestamp` | DateTime |  |
| `submitted_timestamp` | DateTime? | nullable |
| `signature_id` | Guid? | nullable |
| `reviewed_by_user_id` | Guid? | nullable |
| `reviewed_timestamp` | DateTime? | nullable |
| `review_note` | string? | nullable |
| `credential_id` | Guid? | nullable |
| `rating` | int |  |
| `frequency` | string? | nullable |

## `checklist_template`

A skills checklist for a profession and specialty. Immutable once assigned: an edit writes a new row with the next version, so an assignment always shows the questions the clinician actually answered.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | indexed |
| `profession` | string |  |
| `specialty` | string? | nullable |
| `version` | int |  |
| `is_active` | bool | indexed |
| `content` | ChecklistContent? | nullable |
| `sections` | List<ChecklistSection> |  |
| `title` | string |  |
| `items` | List<ChecklistItem> |  |
| `key` | string |  |
| `text` | string |  |

## `clinician`

A clinician whose credentials are tracked. No SSN or date of birth is ever stored (exclusion matching is by NPI, through NpiData).

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `npi` | string? | indexed, nullable |
| `first_name` | string |  |
| `last_name` | string |  |
| `profession` | string? | nullable |
| `email` | string | indexed |
| `phone` | string? | nullable |
| `brand_id` | Guid | indexed |
| `password_hash` | string? | nullable |
| `is_active` | bool |  |
| `time_zone` | string? | nullable |
| `is_demo` | bool |  |
| `first_cleared_timestamp` | DateTime? | nullable |
| `deleted_at` | DateTime? | nullable |
| `deleted_by_user_id` | Guid? | nullable |

## `compact_jurisdiction`

A state or territory's place in a licensure compact (the Nurse Licensure Compact today). A lookup table, not an enum (standards section 3): membership changes by law, so an Admin can correct it without a deploy.  says when someone last checked it against the compact's own list.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `state_code` | string | indexed |
| `compact` | string | indexed |
| `is_member` | bool |  |
| `implementation_status` | CompactImplementationConstants |  |
| `effective_date` | DateTime? | nullable |
| `verified_on` | DateTime |  |

## `contact_preference`

How a clinician may be contacted. Texts need a recorded opt-in (when, where, the exact wording shown). No row means email on, texts off.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | unique index, FK to `clinician` (restrict) |
| `email_opt_in` | bool |  |
| `email_opt_out_timestamp` | DateTime? | nullable |
| `sms_opt_in` | bool |  |
| `sms_opt_in_timestamp` | DateTime? | nullable |
| `sms_opt_in_source` | string? | nullable |
| `sms_consent_text` | string? | nullable, the wording the clinician saw |
| `sms_opt_out_timestamp` | DateTime? | nullable |

## `credential`

One tracked item: a license, certification, registration, certificate, reference or document.  is derived from the latest  plus expiry and is set only by RecomputeCredentialStatus.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `type` | CredentialTypeConstants | indexed |
| `sub_type` | string? | nullable |
| `issuing_body` | string? | nullable |
| `issuing_state` | string? | nullable |
| `number` | string? | nullable |
| `issue_date` | DateTime? | nullable |
| `expiry_date` | DateTime? | indexed, nullable |
| `result` | HealthResultConstants |  |
| `result_date` | DateTime? | nullable |
| `is_multistate` | bool |  |
| `compact_jurisdiction` | string? | nullable |
| `status` | CredentialStatusConstants | indexed |
| `status_timestamp` | DateTime |  |
| `deleted_at` | DateTime? | nullable |

## `credential_document`

File metadata. The bytes live behind IDocumentStore, never in PostgreSQL.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `credential_id` | Guid? | indexed, nullable |
| `storage_key` | string |  |
| `file_name` | string |  |
| `content_type` | string |  |
| `size_bytes` | long |  |
| `sha256` | string |  |
| `uploaded_by_user_id` | Guid |  |

## `credential_revision`

What a credential said after each add, edit or removal: its type, sub-type, issuer, state, number and dates, with who changed it and when. Append-only. Without it the "clinician file as of a date" export could only show today's values. Written in the same SaveChanges as the change itself.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `credential_id` | Guid | indexed |
| `clinician_id` | Guid | indexed |
| `kind` | RevisionKindConstants |  |
| `revised_timestamp` | DateTime | indexed |
| `type` | CredentialTypeConstants |  |
| `sub_type` | string? | nullable |
| `issuing_body` | string? | nullable |
| `issuing_state` | string? | nullable |
| `number` | string? | nullable |
| `issue_date` | DateTime? | nullable |
| `expiry_date` | DateTime? | nullable |
| `changed_by_user_id` | Guid? | nullable |
| `changed_by_name` | string? | nullable |

## `data_migration`

A C# data migration the runner has applied (`Migrations/Manual`).

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | unique index |
| `applied_timestamp` | DateTime |  |

## `document_extraction`

What a reader found in an uploaded document, kept so a person can confirm or correct it (Part I). Pre-fill only: accepting writes an Unverified credential, and nothing here ever verifies one.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `credential_document_id` | Guid | indexed |
| `clinician_id` | Guid | indexed |
| `extractor` | string |  |
| `status` | ExtractionStatusConstants | indexed |
| `error` | string? | nullable |
| `fields` | ExtractionFields? | nullable |
| `accepted_by_user_id` | Guid? | nullable |
| `accepted_timestamp` | DateTime? | nullable |
| `credential_id` | Guid? | nullable |
| `type` | string? | nullable |
| `sub_type` | ExtractionValue? | nullable |
| `number` | ExtractionValue? | nullable |
| `issuing_state` | ExtractionValue? | nullable |
| `issuing_body` | ExtractionValue? | nullable |
| `issue_date` | ExtractionValue? | nullable |
| `expiry_date` | ExtractionValue? | nullable |
| `holder_name` | ExtractionValue? | nullable |
| `value` | string |  |
| `confidence` | double |  |

## `exclusion_check`

One clinician checked against one exclusion list, as returned by NpiData. Append-only.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `list_name` | string |  |
| `source` | VerificationSourceConstants | VerificationSourceConstants |
| `outcome` | ExclusionOutcomeConstants | indexed, ExclusionOutcomeConstants |
| `checked_timestamp` | DateTime |  |
| `checked_by_user_id` | Guid? | nullable |
| `evidence_document_id` | Guid? | indexed, nullable |
| `detail` | string? | nullable |
| `raw_response_hash` | string? | nullable |

## `facility`

A hospital, clinic or other site clinicians are placed at. It is never deleted, only made inactive: assignments cite it.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | indexed |
| `city` | string? | nullable |
| `state` | string | indexed |
| `vms_kind` | VmsKindConstants |  |
| `vms_facility_code` | string? | nullable |
| `is_active` | bool | indexed |

## `health_item_type`

A kind of health or screening item an agency tracks (MMR, TB (IGRA), 10-panel, N95 fit test) with how long it stays valid and whether it can be declined. User-editable data, so a table and not an enum (standards section 3). Seeded; an Admin edits it. The credential editor offers these as sub-types.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `credential_type` | CredentialTypeConstants | indexed |
| `sub_type` | string | indexed |
| `validity_kind` | HealthValidityKindConstants |  |
| `validity_amount` | int? | nullable |
| `season_end_month` | int? | nullable |
| `season_end_day` | int? | nullable |
| `allows_declination` | bool |  |
| `is_active` | bool |  |
| `sort_order` | int |  |

## `integration_event`

One call to an outside system and how it went: the log behind the integrations page. Append-only. Holds the standing word and the outcome, never anything the other system sent back beyond a short message.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `service` | string | indexed |
| `kind` | string |  |
| `clinician_id` | Guid? | indexed, nullable |
| `outcome` | IntegrationOutcomeConstants |  |
| `detail` | string? | nullable |
| `message` | string? | nullable |
| `occurred_timestamp` | DateTime | indexed |

## `message`

The outbox: one email or text to one recipient. A message with a secret link (reset, reference, packet) is stored with the link redacted.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `channel` | MessageChannelConstants | indexed |
| `kind` | MessageKindConstants | indexed |
| `clinician_id` | Guid? | indexed, nullable, FK to `clinician` (restrict) |
| `staff_user_id` | Guid? | nullable, no foreign key |
| `to_address` | string | email or E.164 phone |
| `subject` | string? | nullable |
| `body` | string | rendered text; blanked by the retention sweep |
| `template_key` | string |  |
| `status` | MessageStatusConstants | indexed |
| `provider_message_id` | string? | indexed, nullable |
| `queued_timestamp` | DateTime |  |
| `send_after_timestamp` | DateTime | quiet hours move it to the next morning |
| `sent_timestamp` | DateTime? | nullable |
| `delivered_timestamp` | DateTime? | nullable |
| `error` | string? | nullable |
| `attempt_count` | int |  |
| `segments` | int | text segments as billed; 0 for email |
| `related_entity_type` | string? | nullable |
| `related_entity_id` | Guid? | nullable |
| `dedupe_key` | string? | indexed, nullable |
| `body_purged_timestamp` | DateTime? | nullable |

## `message_template`

The text of a message with `{{placeholders}}`. Seeded by a data migration; an Admin edits the words, never the key.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `key` | string | unique with `channel` |
| `channel` | MessageChannelConstants | unique with `key` |
| `subject` | string? | nullable, email only |
| `body` | string |  |
| `is_active` | bool |  |

## `metric_snapshot`

One day's value of one Insights metric, overall ( null) or for one brand. Written once per day by the snapshot sweep, so the dashboard can draw a trend without recomputing history.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `snapshot_date` | DateTime | indexed |
| `metric_key` | string | indexed |
| `brand_id` | Guid? | indexed, nullable |
| `value` | decimal |  |

## `npi_feed_cursor`

The last NpiData change-feed position read, so monitoring resumes where it stopped.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string | unique index |
| `after_sequence` | long |  |
| `last_run_timestamp` | DateTime? | nullable |

## `nursys_enrollment`

A nurse license being watched through Nursys e-Notify. Created in the same save as the Nursys verification that makes the license watchable (status Requested); the Nursys sweep enrolls it, reads the change notices and withdraws it when the license is removed. One row per license.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `credential_id` | Guid | indexed |
| `status` | NursysEnrollmentStatusConstants | indexed |
| `enrolled_timestamp` | DateTime? | nullable |
| `last_notification_timestamp` | DateTime? | nullable |

## `packet`

A shareable bundle of verified credentials, opened by a facility through a private link. Only the token hash is stored.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `title` | string |  |
| `recipient_note` | string? | nullable |
| `token_hash` | string | unique index |
| `expires_timestamp` | DateTime |  |
| `revoked_timestamp` | DateTime? | nullable |
| `created_by_user_id` | Guid |  |
| `include_evidence` | bool | facility may download the credentials' evidence files; false by default |

## `packet_access`

Every view of a packet. Append-only.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `packet_id` | Guid | indexed |
| `accessed_timestamp` | DateTime | indexed |
| `ip_address` | string? | nullable |
| `user_agent` | string? | nullable |
| `credential_document_id` | Guid? | indexed; null = page view, set = download of that evidence file (no foreign key: the log outlives the file) |

## `packet_item`

A credential included in a packet.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `packet_id` | Guid | unique index |
| `credential_id` | Guid | unique index |
| `sort_order` | int |  |

## `partner_api_key`

A key another system (the job board) presents in X-Api-Key. Only a hash is stored; the key itself is shown once, when it is issued.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `name` | string |  |
| `key_prefix` | string |  |
| `key_hash` | string | indexed |
| `last_used_timestamp` | DateTime? | nullable |
| `revoked_timestamp` | DateTime? | nullable |

## `password_reset_token`

A password-reset link. Only the hash is stored; a wrong, expired or used token gets the same response.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `user_id` | Guid | indexed |
| `is_staff` | bool |  |
| `token_hash` | string | unique index |
| `expires_timestamp` | DateTime |  |
| `used_timestamp` | DateTime? | nullable |

## `record_access`

Who looked at a clinician's health item or its document, and when. Append-only. Written when a staff member opens the item, its history or its file; a clinician looking at their own record is not a disclosure and writes nothing.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `credential_id` | Guid | indexed |
| `credential_document_id` | Guid? | indexed, nullable |
| `staff_user_id` | Guid | indexed |
| `action` | string |  |
| `accessed_timestamp` | DateTime | indexed |
| `ip_address` | string? | nullable |
| `user_agent` | string? | nullable |

## `reference_request`

A reference requested from a referee through an emailed private link. Only the token hash is stored.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `credential_id` | Guid? | indexed, nullable |
| `referee_name` | string |  |
| `referee_email` | string |  |
| `token_hash` | string | unique index |
| `status` | ReferenceStatusConstants | indexed, ReferenceStatusConstants |
| `requested_timestamp` | DateTime |  |
| `expires_timestamp` | DateTime |  |
| `responded_timestamp` | DateTime? | nullable |
| `verified_by_user_id` | Guid? | nullable |
| `responses` | ReferenceResponses? | nullable, jsonb |

## `report_export`

Every report, file and packet PDF a staff member downloads: who, what, when, with which parameters, and the SHA-256 of the exact bytes handed over. Append-only, like the packet access log. Written in the same request as the download.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `staff_user_id` | Guid | indexed |
| `report_key` | string | indexed |
| `format` | ReportFormatConstants |  |
| `file_name` | string |  |
| `parameters` | string? | nullable |
| `row_count` | int? | nullable |
| `byte_count` | int |  |
| `file_sha256` | string |  |

## `requirement_item`



| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `requirement_set_id` | Guid | indexed |
| `credential_type` | CredentialTypeConstants |  |
| `sub_type` | string? | nullable |
| `must_be_verified` | bool |  |
| `must_be_valid_through_assignment_end` | bool |  |
| `accepts_compact_license` | bool |  |
| `accepts_declination` | bool |  |
| `is_optional` | bool |  |
| `notes` | string? | nullable |
| `sort_order` | int |  |

## `requirement_set`

What a facility (or, with no facility, the agency's own library) asks of a clinician for a kind of role, such as "ICU RN". A library set is copied into a facility and adjusted there; the copy is independent.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `facility_id` | Guid? | indexed, nullable |
| `name` | string |  |
| `profession` | string? | nullable |
| `unit` | string? | nullable |
| `is_active` | bool | indexed |

## `screening_order`

A background check or drug screen ordered for a clinician through a screening vendor. Holds the outcome and dates only; the vendor keeps the report. When it completes it writes the matching credential and a verification (source ScreeningVendor).

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `kind` | ScreeningKindConstants |  |
| `vendor` | string |  |
| `vendor_reference` | string |  |
| `package` | string |  |
| `status` | ScreeningStatusConstants | indexed |
| `outcome` | HealthResultConstants |  |
| `note` | string? | nullable |
| `ordered_by_user_id` | Guid |  |
| `ordered_timestamp` | DateTime |  |
| `completed_timestamp` | DateTime? | nullable |
| `credential_id` | Guid? | nullable |
| `authorization_confirmed_timestamp` | DateTime? | nullable |
| `signature_id` | Guid? | nullable |

## `signature`

One click-to-sign record (ESIGN/UETA style): who signed what, the words they agreed to, a SHA-256 of the exact content signed, when, and from where. Append-only: nothing updates or deletes a row; signing a new version of the same thing writes a new row.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `clinician_id` | Guid | indexed |
| `signer_user_id` | Guid |  |
| `signer_is_staff` | bool |  |
| `entity_type` | string | indexed |
| `entity_id` | Guid | indexed |
| `version` | int |  |
| `typed_name` | string |  |
| `image_storage_key` | string? | nullable |
| `consent_text` | string |  |
| `content_sha256` | string |  |
| `signed_timestamp` | DateTime | indexed |
| `ip_address` | string? | nullable |
| `user_agent` | string? | nullable |

## `staff_user`

An agency staff seat. Facilities never get accounts; they open packets through a private link.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `email` | string | unique index |
| `display_name` | string |  |
| `password_hash` | string |  |
| `role` | StaffRoleConstants | indexed, StaffRoleConstants |
| `is_active` | bool |  |
| `last_login_timestamp` | DateTime? | nullable |

## `verification`

One check of one credential. Append-only: never updated or deleted.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `credential_id` | Guid | indexed |
| `source` | VerificationSourceConstants | indexed, VerificationSourceConstants |
| `status` | VerificationStatusConstants | indexed, VerificationStatusConstants |
| `checked_timestamp` | DateTime |  |
| `checked_by_user_id` | Guid? | nullable |
| `evidence_document_id` | Guid? | indexed, nullable |
| `raw_response_hash` | string? | nullable |
| `notes` | string? | nullable |

## `vms_submission`

A clinician's packet sent to a facility's vendor management system for one assignment. The history is every status the system has reported, oldest first.

| Column | Type | Notes |
|---|---|---|
| `id` | Guid | primary key |
| `assignment_id` | Guid | indexed |
| `clinician_id` | Guid | indexed |
| `packet_id` | Guid? | nullable |
| `kind` | VmsKindConstants |  |
| `facility_code` | string? | nullable |
| `reference` | string? | nullable |
| `status` | VmsStatusConstants | indexed |
| `note` | string? | nullable |
| `submitted_by_user_id` | Guid? | nullable |
| `submitted_timestamp` | DateTime |  |
| `last_checked_timestamp` | DateTime? | nullable |
| `history` | List<VmsHistoryEntry>? | nullable |
| `status` | VmsStatusConstants |  |
| `at` | DateTime |  |
| `note` | string? | nullable |
