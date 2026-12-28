# Graph Report - credentialvault  (2026-10-24)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 3020 nodes · 7882 edges · 159 communities (132 shown, 27 thin omitted)
- Extraction: 93% EXTRACTED · 7% INFERRED · 0% AMBIGUOUS · INFERRED: 533 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e3e3a95c`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 7
- Community 8
- Community 9
- Community 10
- Community 11
- Community 12
- Community 13
- Community 14
- Community 15
- Community 16
- Community 17
- Community 18
- Community 19
- Community 20
- Community 21
- Community 22
- Community 23
- Community 24
- Community 25
- Community 26
- Community 27
- Community 28
- Community 29
- Community 30
- Community 31
- Community 32
- Community 33
- Community 34
- Community 35
- Community 36
- Community 37
- Community 38
- Community 39
- Community 40
- Community 41
- Community 42
- Community 43
- Community 44
- Community 45
- Community 46
- Community 47
- Community 48
- Community 49
- Community 50
- Community 51
- Community 52
- Community 53
- Community 54
- Community 55
- Community 56
- Community 57
- Community 58
- Community 59
- Community 60
- Community 61
- Community 62
- Community 63
- Community 64
- Community 65
- Community 66
- Community 67
- Community 68
- Community 69
- Community 70
- Community 71
- Community 72
- Community 73
- Community 74
- Community 75
- Community 76
- Community 77
- Community 78
- Community 79
- Community 80
- Community 81
- Community 82
- Community 83
- Community 84
- Community 85
- Community 86
- Community 87
- Community 88
- Community 89
- Community 90
- Community 91
- Community 92
- Community 93
- Community 94
- Community 95
- Community 96
- Community 97
- Community 98
- Community 99
- Community 100
- Community 101
- Community 102
- Community 103
- Community 104
- Community 105
- Community 106
- Community 107
- Community 108
- Community 109
- Community 110
- Community 111
- Community 112
- Community 113
- Community 114
- Community 115
- Community 116
- Community 117
- Community 118
- Community 119
- Community 120
- Community 121
- Community 122
- Community 123
- Community 124
- Community 125
- Community 126
- Community 127
- Community 128
- Community 129
- Community 130
- Community 131
- Community 132
- Community 133
- Community 134
- Community 135
- Community 136
- Community 137
- Community 138
- Community 139
- Community 140
- Community 141
- Community 142
- Community 143
- Community 144
- Community 145
- Community 146
- Community 147
- Community 148
- Community 149
- Community 150
- Community 151
- Community 152
- Community 153
- Community 154
- Community 155
- Community 156

## God Nodes (most connected - your core abstractions)
1. `DataContext` - 49 edges
2. `ErrorNotice()` - 48 edges
3. `TestBase` - 42 edges
4. `Loading()` - 42 edges
5. `json()` - 37 edges
6. `MockDataSeeder` - 35 edges
7. `CredentialModel` - 35 edges
8. `ClinicianModel` - 34 edges
9. `PacketServiceTests` - 32 edges
10. `NpiProviderRecord` - 29 edges

## Surprising Connections (you probably didn't know these)
- `TestBase` --calls--> `ServiceConfiguration`  [INFERRED]
  src/Nullref.CredentialVault.DataStorage.Services.Core.Tests/TestBase.cs → src/Nullref.CredentialVault.DataStorage.Services.Core/ServiceBase.cs
- `AuthContextValue` --references--> `CurrentUser`  [EXTRACTED]
  src/Nullref.CredentialVault.Website/src/auth/auth.tsx → src/Nullref.CredentialVault.Website/src/lib/types.ts
- `PacketService` --inherits--> `ServiceBase`  [EXTRACTED]
  src/Nullref.CredentialVault.DataStorage.Services.Core/Features/Packet/Services/PacketService.cs → src/Nullref.CredentialVault.DataStorage.Services.Core/ServiceBase.cs
- `ReferenceService` --references--> `INotificationService`  [EXTRACTED]
  src/Nullref.CredentialVault.DataStorage.Services.Core/Features/Reference/Services/ReferenceService.cs → src/Nullref.CredentialVault.DataStorage.Services.Core/Features/Notification/Services/NotificationService.cs
- `ReferenceService` --inherits--> `ServiceBase`  [EXTRACTED]
  src/Nullref.CredentialVault.DataStorage.Services.Core/Features/Reference/Services/ReferenceService.cs → src/Nullref.CredentialVault.DataStorage.Services.Core/ServiceBase.cs

## Import Cycles
- None detected.

## Communities (159 total, 27 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.04
Nodes (93): acknowledgeAlert(), ApiError, changePassword(), createClinician(), createCredential(), createPacket(), createStaff(), createStaffSetupLink() (+85 more)

### Community 1 - "Community 1"
Cohesion: 0.05
Nodes (31): RecordManualExclusionModel, ClinicianId, Detail, EvidenceDocumentId, ListName, Outcome, CreatedPacketModel, Packet (+23 more)

### Community 2 - "Community 2"
Cohesion: 0.13
Nodes (59): react, useMe(), CredentialStatusBadge(), StatusBadge(), ConfirmDialog(), Empty(), ErrorNotice(), Loading() (+51 more)

### Community 3 - "Community 3"
Cohesion: 0.12
Nodes (12): AlertController, AppControllerBase, AuthController, BrandController, ClinicianController, CredentialController, ExclusionCheckController, PacketController (+4 more)

### Community 4 - "Community 4"
Cohesion: 0.06
Nodes (11): Nullref.CredentialVault.DataStorage.Migrations, Nullref.CredentialVault.DataStorage, Nullref.CredentialVault.MockData.TestHarness, Nullref.CredentialVault.Infrastructure, Nullref.CredentialVault.Integrations.Hirehub.Models, Nullref.CredentialVault.Domain.Types, Nullref.CredentialVault.Integrations.Hirehub.Utilities, Nullref.CredentialVault.Infrastructure.ConfigurationProviders (+3 more)

### Community 5 - "Community 5"
Cohesion: 0.04
Nodes (61): CurrentUserModel, ClinicianId, DisplayName, Permissions, Role, SeatRole, UserId, MaxLengthValues (+53 more)

### Community 6 - "Community 6"
Cohesion: 0.09
Nodes (47): react-router-dom, AlertsPage, App(), ClinicianDetailPage, CliniciansPage, DashboardPage, ForgotPasswordPage, Home() (+39 more)

### Community 7 - "Community 7"
Cohesion: 0.09
Nodes (3): Nullref.CredentialVault.WebsiteApi.Authorization, Nullref.CredentialVault.WebsiteApi.ServiceInstallers, Nullref.CredentialVault.WebsiteApi.Controllers

### Community 8 - "Community 8"
Cohesion: 0.06
Nodes (34): ExclusionCheckServiceTests, NpiChangeTypes, NpiExclusionEntry, Detail, IsCurrent, ListName, NpiListedLicense, Number (+26 more)

### Community 9 - "Community 9"
Cohesion: 0.09
Nodes (41): Dialog(), Field(), fieldError(), CredentialFormDialog(), submit(), ExclusionSection(), LISTS, ManualExclusionDialog() (+33 more)

### Community 10 - "Community 10"
Cohesion: 0.12
Nodes (7): Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models, Extensions

### Community 11 - "Community 11"
Cohesion: 0.09
Nodes (26): CreateStaffUserModel, DisplayName, Email, Role, StaffSetupLinkModel, ExpiresTimestamp, StaffUser, Token (+18 more)

### Community 12 - "Community 12"
Cohesion: 0.08
Nodes (22): RecordVerificationModel, CredentialId, EvidenceDocumentId, Notes, ObservedExpiryDate, Status, IVerificationService, VerificationService (+14 more)

### Community 13 - "Community 13"
Cohesion: 0.11
Nodes (11): StandingService, CredentialStatusServiceTests, StandingServiceTests, Standing, VerificationServiceTests, TestBase, Alerts, Exclusions (+3 more)

### Community 14 - "Community 14"
Cohesion: 0.09
Nodes (4): DataConventionTests, Entities, ModelConventionTests, ServiceConventionTests

### Community 15 - "Community 15"
Cohesion: 0.09
Nodes (7): CredentialDocumentService, ICredentialDocumentService, MonitoringWorker, Tick, InMemoryDocumentStore, DiskDocumentStore, IDocumentStore

### Community 16 - "Community 16"
Cohesion: 0.08
Nodes (37): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, globals, jsdom, openapi-typescript (+29 more)

### Community 17 - "Community 17"
Cohesion: 0.10
Nodes (15): ClinicianModel, Brand, BrandId, ClinicianId, CreatedTimestamp, Email, FirstName, HasLogin (+7 more)

### Community 18 - "Community 18"
Cohesion: 0.17
Nodes (4): Nullref.CredentialVault.MockData, MockDataSeeder, DemoLink, Plan

### Community 19 - "Community 19"
Cohesion: 0.10
Nodes (18): Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Verification, Nullref.CredentialVault.DataStorage.Services.Core.Features.Clinician.Utilities, Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services, Nullref.CredentialVault.Integrations.Licensing.Services, Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Utilities, Nullref.CredentialVault.Integrations.NpiData.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services, Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services (+10 more)

### Community 20 - "Community 20"
Cohesion: 0.10
Nodes (5): Nullref.CredentialVault.WebsiteApi.Tests.Controllers, AccessControlIT, ProtectedGetRoutes, IntegrationTestBase, TokenLinkIT

### Community 21 - "Community 21"
Cohesion: 0.07
Nodes (6): Assemblies, Actions, ControllerTypes, Models, ServiceTypes, ControllerConventionTests

### Community 22 - "Community 22"
Cohesion: 0.10
Nodes (9): Nullref.CredentialVault.DataStorage.Configuration, AlertConfiguration, ClinicianConfiguration, CredentialConfiguration, CredentialDocumentConfiguration, ExclusionCheckConfiguration, PacketAccessConfiguration, PacketItemConfiguration (+1 more)

### Community 23 - "Community 23"
Cohesion: 0.11
Nodes (3): MockDataSeederTests, MappingTests, AuthControllerIT

### Community 24 - "Community 24"
Cohesion: 0.07
Nodes (27): CredentialDocumentModel, ClinicianId, ContentType, CredentialDocumentId, CredentialId, FileName, SizeBytes, UploadedTimestamp (+19 more)

### Community 25 - "Community 25"
Cohesion: 0.10
Nodes (21): NpiChange, ChangeType, DetectedTimestamp, Npi, Sequence, Summary, NpiChangePage, HasMore (+13 more)

### Community 26 - "Community 26"
Cohesion: 0.14
Nodes (9): ForgotPasswordModel, Email, ResetPasswordModel, Email, NewPassword, Token, Account, IPasswordService (+1 more)

### Community 27 - "Community 27"
Cohesion: 0.07
Nodes (16): DataContext, Alert, Brand, Clinician, Credential, CredentialDocument, ExclusionCheck, NpiFeedCursor (+8 more)

### Community 28 - "Community 28"
Cohesion: 0.08
Nodes (9): Nullref.CredentialVault.Integrations.Hirehub.Services, Nullref.CredentialVault.WebsiteApi, Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Services, Nullref.CredentialVault.WebsiteApi.Exceptions, Nullref.CredentialVault.Integrations.Hirehub.ServiceInstallers, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Standing, Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models, IStandingService (+1 more)

### Community 29 - "Community 29"
Cohesion: 0.09
Nodes (8): Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Utilities, Nullref.CredentialVault.DataStorage.Services.Core, Nullref.CredentialVault.WebsiteApi.ValidatorTests, Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Services, ConfigHelper, SiteName, SiteUrl, ValidationFailure

### Community 30 - "Community 30"
Cohesion: 0.10
Nodes (24): react-dom, @tanstack/react-query, dependencies, react@^18.3.1, react-dom@^18.3.1, react-router-dom@^6.30.0, @tanstack/react-query@^5.62.0, AuthContext (+16 more)

### Community 31 - "Community 31"
Cohesion: 0.12
Nodes (14): LoginModel, Email, Password, MaxLengthValues, TokenResultModel, AccessToken, ExpiresAtUtc, Role (+6 more)

### Community 32 - "Community 32"
Cohesion: 0.07
Nodes (26): PermissionCategories, PermissionConstants, AlertAcknowledge, AlertView, ClinicianDelete, ClinicianEdit, ClinicianView, CredentialDelete (+18 more)

### Community 33 - "Community 33"
Cohesion: 0.14
Nodes (6): Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Credential, CredentialService, ICredentialService, CredentialStatusService, ICredentialStatusService

### Community 34 - "Community 34"
Cohesion: 0.13
Nodes (8): AlertService, IAlertService, IMonitoringSweeps, MonitoringSweeps, Watched, ServiceBase, _dateService, _localCache

### Community 35 - "Community 35"
Cohesion: 0.14
Nodes (4): ExclusionCheckService, IExclusionCheckService, IReferenceService, IStaffService

### Community 36 - "Community 36"
Cohesion: 0.12
Nodes (24): EFCore.NamingConventions, Nullref.Common.Serialization, Nullref.EFCore.Extensions, Nullref.NpiData.ApiClient, Nullref.CredentialVault.DataStorage, Microsoft.EntityFrameworkCore, Npgsql.EntityFrameworkCore.PostgreSQL, Nullref.Common.EFFunctional (+16 more)

### Community 37 - "Community 37"
Cohesion: 0.16
Nodes (5): IPermissionService, PermissionService, RolePermissions, PermissionServiceTests, Permissions

### Community 38 - "Community 38"
Cohesion: 0.18
Nodes (15): @playwright/test, signIn(), signInAsAdmin(), clinicians, Cred, fail(), installApi(), Json (+7 more)

### Community 39 - "Community 39"
Cohesion: 0.11
Nodes (15): LicenseCheckResult, CheckedByUserId, EvidenceDocumentId, Handled, Notes, ObservedExpiryDate, RawResponseHash, Source (+7 more)

### Community 40 - "Community 40"
Cohesion: 0.14
Nodes (20): can(), canAny(), clinician, staff, useCreateStaff(), useStaff(), useStaffSetupLink(), useUpdateStaff() (+12 more)

### Community 41 - "Community 41"
Cohesion: 0.17
Nodes (4): HirehubClinicianService, IHirehubClinicianService, HirehubServiceBase, HirehubExternalId

### Community 42 - "Community 42"
Cohesion: 0.09
Nodes (22): MaxLengthValues, ReferenceRequest, Clinician, ClinicianId, Credential, CredentialId, ExpiresTimestamp, Id (+14 more)

### Community 43 - "Community 43"
Cohesion: 0.10
Nodes (17): ExclusionCheckModel, CheckedByUserId, CheckedTimestamp, ClinicianId, Detail, EvidenceDocumentId, ExclusionCheckId, ListName (+9 more)

### Community 47 - "Community 47"
Cohesion: 0.13
Nodes (9): Extensions, Extensions, Extensions, Seeded, CanPrescribe, Clinician, Index, IsNurse (+1 more)

### Community 49 - "Community 49"
Cohesion: 0.10
Nodes (20): PublicPacketItemModel, Documents, ExpiryDate, IssuingBody, IssuingState, Number, Status, Type (+12 more)

### Community 50 - "Community 50"
Cohesion: 0.12
Nodes (17): vitest, CREDENTIAL_STATUS, CREDENTIAL_TYPES, EXCLUSION_OUTCOME, MANUAL_OUTCOMES, REFERENCE_STATUS, SHAREABLE, SOURCE_LABELS (+9 more)

### Community 51 - "Community 51"
Cohesion: 0.11
Nodes (19): scripts, build, check:api, dev, format, format:check, generate:api, generate:api:live (+11 more)

### Community 52 - "Community 52"
Cohesion: 0.11
Nodes (18): compilerOptions, allowImportingTsExtensions, isolatedModules, jsx, lib, module, moduleDetection, moduleResolution (+10 more)

### Community 53 - "Community 53"
Cohesion: 0.15
Nodes (8): Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Staff, Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Services, Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Auth, Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services, AuthRoles

### Community 54 - "Community 54"
Cohesion: 0.11
Nodes (14): CredentialModel, ClinicianFirstName, ClinicianId, ClinicianLastName, CredentialId, DaysUntilExpiry, ExpiryDate, IssueDate (+6 more)

### Community 55 - "Community 55"
Cohesion: 0.19
Nodes (6): INotificationService, LogOnlyNotificationService, FakeNotificationService, Alerts, ReferenceRequests, ResetTokens

### Community 56 - "Community 56"
Cohesion: 0.15
Nodes (12): IServiceConfiguration, Context, DateService, LocalCache, LoggerFactory, UserContextService, ServiceConfiguration, Context (+4 more)

### Community 57 - "Community 57"
Cohesion: 0.12
Nodes (15): HirehubPushOutcome, Created, Failed, Skipped, Unchanged, Updated, HirehubPushResult, Code (+7 more)

### Community 58 - "Community 58"
Cohesion: 0.16
Nodes (6): Nullref.CredentialVault.WebsiteApi.Middleware, ExceptionHandlerMiddlewareExtensions, SecurityHeadersMiddleware, SecurityHeadersMiddlewareExtensions, UserContextMiddleware, UserContextMiddlewareExtensions

### Community 59 - "Community 59"
Cohesion: 0.24
Nodes (3): MediatRInstaller, RateLimiterInstaller, SwaggerInstaller

### Community 60 - "Community 60"
Cohesion: 0.14
Nodes (11): HirehubSyncResult, Aborted, AbortReason, Created, Failed, Failures, Planned, Skipped (+3 more)

### Community 61 - "Community 61"
Cohesion: 0.12
Nodes (16): Credential, Clinician, ClinicianId, CredentialDocumentList, DeletedAt, ExpiryDate, Id, IssueDate (+8 more)

### Community 62 - "Community 62"
Cohesion: 0.19
Nodes (5): ChangePasswordModel, CurrentPassword, NewPassword, PasswordHasher, PasswordTests

### Community 63 - "Community 63"
Cohesion: 0.15
Nodes (10): AlertQueryModel, ClinicianId, IncludeAcknowledged, TypeFilter, ClinicianListQueryModel, BrandFilter, IsActiveFilter, VerificationQueueQueryModel (+2 more)

### Community 64 - "Community 64"
Cohesion: 0.13
Nodes (15): MediatR.Extensions.Microsoft.DependencyInjection, MicroElements.Swashbuckle.NodaTime, Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.AspNetCore.Mvc.Versioning, Microsoft.AspNetCore.Mvc.Versioning.ApiExplorer, Nullref.Common.SwaggerConfiguration, Serilog.AspNetCore, Swashbuckle.AspNetCore (+7 more)

### Community 65 - "Community 65"
Cohesion: 0.20
Nodes (7): HirehubSettings, ApiToken, BaseUrl, Enabled, IsConfigured, SyncBatchSize, ServiceTests

### Community 66 - "Community 66"
Cohesion: 0.13
Nodes (15): Clinician, Brand, BrandId, DeletedAt, DeletedByUserId, Email, FirstName, Id (+7 more)

### Community 68 - "Community 68"
Cohesion: 0.25
Nodes (7): PartnerApiKey, Key, Name, PartnerApiSettings, Keys, ApiKeyAttribute, ApiKeyAttributeTests

### Community 69 - "Community 69"
Cohesion: 0.13
Nodes (15): CredentialStanding, Blocked, Expiring, Incomplete, Verified, CredentialSummary, AsOfUtc, Blocked (+7 more)

### Community 72 - "Community 72"
Cohesion: 0.21
Nodes (7): Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Models, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Brand, Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Services, BrandService, IBrandService, BrandServiceTests, Brands

### Community 73 - "Community 73"
Cohesion: 0.14
Nodes (14): Alert, AcknowledgedByUserId, AcknowledgedTimestamp, AssignedToUserId, Clinician, ClinicianId, Credential, CredentialId (+6 more)

### Community 74 - "Community 74"
Cohesion: 0.14
Nodes (14): ExclusionCheck, CheckedByUserId, CheckedTimestamp, Clinician, ClinicianId, Detail, EvidenceDocument, EvidenceDocumentId (+6 more)

### Community 75 - "Community 75"
Cohesion: 0.14
Nodes (14): MaxLengthValues, Packet, Clinician, ClinicianId, CreatedByUserId, ExpiresTimestamp, Id, IncludeEvidence (+6 more)

### Community 76 - "Community 76"
Cohesion: 0.14
Nodes (13): MaxLengthValues, Verification, CheckedByUserId, CheckedTimestamp, Credential, CredentialId, EvidenceDocument, EvidenceDocumentId (+5 more)

### Community 77 - "Community 77"
Cohesion: 0.15
Nodes (12): ReferenceRequestModel, ClinicianId, CredentialId, ExpiresTimestamp, RefereeEmail, RefereeName, ReferenceRequestId, RequestedTimestamp (+4 more)

### Community 78 - "Community 78"
Cohesion: 0.14
Nodes (14): VerificationQueueItemModel, AddedTimestamp, CanTryAutomatic, ClinicianFirstName, ClinicianId, ClinicianLastName, CredentialId, DaysUntilExpiry (+6 more)

### Community 79 - "Community 79"
Cohesion: 0.17
Nodes (5): UserContextModel, HasUserValue, ApiSpecTest, ServiceInstallerTests, RegisteredServices

### Community 81 - "Community 81"
Cohesion: 0.28
Nodes (3): CredentialSummaryService, ICredentialSummaryService, CredentialRollup

### Community 82 - "Community 82"
Cohesion: 0.23
Nodes (3): Nullref.CredentialVault.Infrastructure.Tests, SecureToken, SecureTokenTests

### Community 83 - "Community 83"
Cohesion: 0.15
Nodes (12): MockDataResult, Alerts, Brands, Clinicians, Credentials, ExclusionChecks, Links, Packets (+4 more)

### Community 84 - "Community 84"
Cohesion: 0.15
Nodes (13): MediatR, Microsoft.Extensions.Hosting.Abstractions, Microsoft.Extensions.Http, Nullref.Analyzers.CommandQueryGenerator, Nullref.Common.Caching, Nullref.Common.TextToQuery, System.IdentityModel.Tokens.Jwt, Nullref.CredentialVault.DataStorage.Services.Core (+5 more)

### Community 85 - "Community 85"
Cohesion: 0.15
Nodes (7): cli, committed, dir, fresh, parsed, root, spec

### Community 86 - "Community 86"
Cohesion: 0.15
Nodes (13): CredentialDocument, Clinician, ClinicianId, ContentType, Credential, CredentialId, FileName, Id (+5 more)

### Community 87 - "Community 87"
Cohesion: 0.15
Nodes (12): AlertModel, AcknowledgedByUserId, AcknowledgedTimestamp, AlertId, ClinicianFirstName, ClinicianId, ClinicianLastName, CredentialId (+4 more)

### Community 89 - "Community 89"
Cohesion: 0.17
Nodes (9): CredentialDocumentRules, AllowedExtensionsMessage, MaxSizeMessage, UploadCredentialDocumentModel, ClinicianId, Content, ContentType, CredentialId (+1 more)

### Community 90 - "Community 90"
Cohesion: 0.18
Nodes (4): Nullref.CredentialVault.WebsiteApi.ApiClient, ClientBase, TemplateAuthorization, TemplateRequestHeaders

### Community 91 - "Community 91"
Cohesion: 0.20
Nodes (7): Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Utilities, Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Services, Nullref.CredentialVault.DataStorage.Services.Core.Tests, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Reference, Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services, Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Utilities

### Community 93 - "Community 93"
Cohesion: 0.18
Nodes (3): CustomWebApplicationFactory, ClinicianId, OtherClinicianId

### Community 94 - "Community 94"
Cohesion: 0.17
Nodes (12): environment, ASPNETCORE_URLS, DocumentStore__RootPath, Hirehub__ApiToken, Hirehub__BaseUrl, Hirehub__Enabled, Jwt__Audience, Jwt__SigningKey (+4 more)

### Community 95 - "Community 95"
Cohesion: 0.17
Nodes (12): Nullref.HireHub.IntegrationApi.ApiClient, Nullref.CredentialVault.Integrations.Hirehub, Nullref.Common.DependencyInjection, Nullref.Common.Logging, Nullref.Common.ModelBases, Nullref.CredentialVault.Integrations.Hirehub.Tests, coverlet.collector, Microsoft.EntityFrameworkCore.InMemory (+4 more)

### Community 96 - "Community 96"
Cohesion: 0.17
Nodes (11): System.ComponentModel.Annotations, System.Text.Json, net10.0, NodaTime, NodaTime.Serialization.SystemTextJson, Nullref.CredentialVault.WebsiteApi.ValidatorTests, coverlet.collector, Microsoft.EntityFrameworkCore.InMemory (+3 more)

### Community 97 - "Community 97"
Cohesion: 0.21
Nodes (9): CredentialDocumentContentModel, Content, ContentType, FileName, DownloadPacketDocumentModel, CredentialDocumentId, IpAddress, Token (+1 more)

### Community 98 - "Community 98"
Cohesion: 0.17
Nodes (11): AlertTypeConstants, Discrepancy, ExclusionHit, Expired, Expiring30Days, Expiring60Days, Expiring7Days, Expiring90Days (+3 more)

### Community 99 - "Community 99"
Cohesion: 0.17
Nodes (11): VerificationSourceConstants, Abms, DeaNtis, Fsmb, Manual, Npdb, NpiDataExclusion, NpiDataNppes (+3 more)

### Community 100 - "Community 100"
Cohesion: 0.18
Nodes (9): ErrorMessageResponseModel, ErrorMessage, UnprocessableEntityResponseModel, Errors, ValidationResponseModel, Status, Title, TraceId (+1 more)

### Community 101 - "Community 101"
Cohesion: 0.18
Nodes (11): coverlet.msbuild, Microsoft.AspNetCore.Mvc.Testing, Nullref.Common.SwaggerGeneration, xunit.runner.console, Nullref.CredentialVault.WebsiteApi.Tests, coverlet.collector, Microsoft.EntityFrameworkCore.InMemory, Microsoft.NET.Test.Sdk (+3 more)

### Community 102 - "Community 102"
Cohesion: 0.18
Nodes (11): Microsoft.EntityFrameworkCore.Design, Npgsql, Nullref.CredentialVault.DataStorage.Migrations, Microsoft.Extensions.Configuration, Microsoft.Extensions.Configuration.CommandLine, Microsoft.Extensions.Configuration.EnvironmentVariables, Microsoft.Extensions.Configuration.Json, Npgsql.EntityFrameworkCore.PostgreSQL (+3 more)

### Community 103 - "Community 103"
Cohesion: 0.18
Nodes (10): UpdateClinicianModel, BrandId, ClinicianId, Email, FirstName, IsActive, LastName, Npi (+2 more)

### Community 104 - "Community 104"
Cohesion: 0.18
Nodes (10): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, launchUrl, profiles (+2 more)

### Community 106 - "Community 106"
Cohesion: 0.20
Nodes (8): CreateCredentialModel, ClinicianId, ExpiryDate, IssueDate, IssuingBody, IssuingState, Number, Type

### Community 107 - "Community 107"
Cohesion: 0.20
Nodes (10): Serilog.Extensions.Logging, Nullref.CredentialVault.MockData.TestHarness, Microsoft.EntityFrameworkCore, Microsoft.Extensions.Configuration, Microsoft.Extensions.Configuration.CommandLine, Microsoft.Extensions.Configuration.EnvironmentVariables, Microsoft.Extensions.Configuration.Json, Serilog.Formatting.Compact (+2 more)

### Community 108 - "Community 108"
Cohesion: 0.20
Nodes (9): MaxLengthValues, PacketAccess, AccessedTimestamp, CredentialDocumentId, Id, IpAddress, Packet, PacketId (+1 more)

### Community 109 - "Community 109"
Cohesion: 0.20
Nodes (9): MaxLengthValues, StaffUser, DisplayName, Email, Id, IsActive, LastLoginTimestamp, PasswordHash (+1 more)

### Community 110 - "Community 110"
Cohesion: 0.20
Nodes (9): CredentialTypeConstants, BoardCertification, DeaRegistration, ExclusionStatus, LifeSupportCertificate, Reference, StateLicense, SupportingDocument (+1 more)

### Community 111 - "Community 111"
Cohesion: 0.20
Nodes (10): Scenario, Discrepancy, Expired, ExpiringLater, ExpiringSoon, Healthy, NotFound, PendingManual (+2 more)

### Community 112 - "Community 112"
Cohesion: 0.25
Nodes (3): AutoTrimAttribute, HasPermissionAttribute, HasPermissionSkipValidateAttribute

### Community 114 - "Community 114"
Cohesion: 0.25
Nodes (4): Nullref.CredentialVault.Integrations.NpiData.ServiceInstallers, NpiDataInstaller, NpiDataSettings, BaseUrl

### Community 115 - "Community 115"
Cohesion: 0.22
Nodes (9): POSTGRES_DB, POSTGRES_PASSWORD, POSTGRES_USER, environment, image, ports, restart, volumes (+1 more)

### Community 117 - "Community 117"
Cohesion: 0.22
Nodes (8): MaxLengthValues, PasswordResetToken, ExpiresTimestamp, Id, IsStaff, TokenHash, UsedTimestamp, UserId

### Community 118 - "Community 118"
Cohesion: 0.22
Nodes (8): CreateClinicianModel, BrandId, Email, FirstName, LastName, Npi, Phone, Profession

### Community 119 - "Community 119"
Cohesion: 0.22
Nodes (8): CredentialStatusConstants, Expired, Expiring, Flagged, Rejected, Unknown, Unverified, Verified

### Community 121 - "Community 121"
Cohesion: 0.25
Nodes (7): networks, shared-web, services, external, volumes, documents, pgdata

### Community 122 - "Community 122"
Cohesion: 0.25
Nodes (8): container_name, depends_on, networks, restart, volumes, migrate, condition, api

### Community 123 - "Community 123"
Cohesion: 0.25
Nodes (6): Brand, ClinicianList, Id, IsActive, Name, MaxLengthValues

### Community 125 - "Community 125"
Cohesion: 0.25
Nodes (7): PacketItem, Credential, CredentialId, Id, Packet, PacketId, SortOrder

### Community 126 - "Community 126"
Cohesion: 0.25
Nodes (7): UpdateCredentialModel, CredentialId, ExpiryDate, IssueDate, IssuingBody, IssuingState, Number

### Community 127 - "Community 127"
Cohesion: 0.25
Nodes (7): ReferenceStatusConstants, Declined, Expired, Received, Requested, Unknown, Verified

### Community 128 - "Community 128"
Cohesion: 0.25
Nodes (7): VerificationStatusConstants, Discrepancy, Failed, NotFoundInSource, Pending, Unknown, Verified

### Community 129 - "Community 129"
Cohesion: 0.29
Nodes (6): MaxLengthValues, NpiFeedCursor, AfterSequence, Id, LastRunTimestamp, Name

### Community 131 - "Community 131"
Cohesion: 0.38
Nodes (4): Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Services, Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Packet, Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Models, Nullref.CredentialVault.DataStorage.Services.Core.Features.Packet.Utilities

### Community 133 - "Community 133"
Cohesion: 0.33
Nodes (3): Program, Startup, Configuration

### Community 136 - "Community 136"
Cohesion: 0.29
Nodes (7): Nullref.CredentialVault.DataStorage.Services.Core.Tests, coverlet.collector, Microsoft.EntityFrameworkCore.InMemory, Microsoft.NET.Test.Sdk, Moq, xunit, xunit.runner.visualstudio

### Community 137 - "Community 137"
Cohesion: 0.29
Nodes (6): StaffRoleConstants, Admin, Credentialer, Recruiter, Unknown, Viewer

### Community 138 - "Community 138"
Cohesion: 0.29
Nodes (7): Nullref.CredentialVault.Infrastructure.Tests, coverlet.collector, Microsoft.EntityFrameworkCore.InMemory, Microsoft.NET.Test.Sdk, Moq, xunit, xunit.runner.visualstudio

### Community 139 - "Community 139"
Cohesion: 0.52
Nodes (3): PASSWORD, signIn(), signInAsStaff()

### Community 140 - "Community 140"
Cohesion: 0.29
Nodes (7): RateLimiterSettings, AuthPermitLimit, PartnerPermitLimit, PermitLimit, QueueLimit, TokenPermitLimit, WindowSeconds

### Community 142 - "Community 142"
Cohesion: 0.33
Nodes (6): postgres, ConnectionStrings__Default, depends_on, environment, condition, migrate

### Community 144 - "Community 144"
Cohesion: 0.40
Nodes (3): DataMigrationContext, DesignTimeDbContextFactory, Program

### Community 145 - "Community 145"
Cohesion: 0.33
Nodes (5): CredentialListQueryModel, ClinicianFilter, ExpiringWithinDays, StatusFilter, TypeFilter

### Community 146 - "Community 146"
Cohesion: 0.33
Nodes (5): CreateReferenceRequestModel, ClinicianId, CredentialId, RefereeEmail, RefereeName

### Community 147 - "Community 147"
Cohesion: 0.33
Nodes (5): ExclusionOutcomeConstants, Clear, Listed, ManualReviewNeeded, Unknown

### Community 148 - "Community 148"
Cohesion: 0.33
Nodes (5): JwtSettings, Audience, ExpirationDays, Issuer, SigningKey

### Community 149 - "Community 149"
Cohesion: 0.33
Nodes (5): endOfLine, printWidth, semi, singleQuote, trailingComma

### Community 150 - "Community 150"
Cohesion: 0.40
Nodes (5): interval, retries, test, timeout, healthcheck

### Community 151 - "Community 151"
Cohesion: 0.40
Nodes (4): vite, @vitejs/plugin-react, vite@^5.4.11, @vitejs/plugin-react@^4.3.4

### Community 153 - "Community 153"
Cohesion: 0.67
Nodes (4): build, context, dockerfile, build

## Knowledge Gaps
- **810 isolated node(s):** `ClinicianId`, `Detail`, `EvidenceDocumentId`, `ListName`, `Outcome` (+805 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 1136 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **27 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Nullref.CredentialVault.Infrastructure` connect `Community 4` to `Community 65`, `Community 132`, `Community 68`, `Community 7`, `Community 44`, `Community 15`, `Community 112`, `Community 19`, `Community 148`, `Community 152`, `Community 155`, `Community 28`, `Community 29`?**
  _High betweenness centrality (0.085) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `DataContext` (e.g. with `.Main()` and `.TheContextBuilds()`) actually correct?**
  _`DataContext` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `ClinicianId`, `Detail`, `EvidenceDocumentId` to the rest of the system?**
  _810 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.04101010101010101 - nodes in this community are weakly interconnected._
- **Why does `HtmlSanitizer` connect `Community 132` to `Community 36`?**
  _High betweenness centrality (0.070) - this node is a cross-community bridge._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.05493133583021224 - nodes in this community are weakly interconnected._
- **Should `Community 2` be split into smaller, more focused modules?**
  _Cohesion score 0.12526315789473685 - nodes in this community are weakly interconnected._