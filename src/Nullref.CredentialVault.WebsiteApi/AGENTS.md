# AGENTS.md

## What this is

`Nullref.CredentialVault.WebsiteApi`: REST API on port 6250 (Development: http://localhost:6250, Swagger at /api/swagger).

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Layout

- `Controllers/`: one per resource (`Auth`, `Brand`, `Clinician`, `Credential`, `CredentialDocument`, `Verification`, `ExclusionCheck`, `Alert`, `Reference`, `Packet`, `Staff`). Thin: one `_mediator.Send` each, classic constructors, `[SwaggerOperation]` on every action, `internal const` route paths. `DefaultApiResponses` (copied from the reference solution) documents responses by action-name prefix.
- `Authorization/`: `HasPermission` (role to permission through `RolePermissions` in Services.Core, role read from the database on every call) and `HasPermissionSkipValidate` (marks anonymous routes and routes a clinician may use on their own record, where the service decides).
- `Middleware/`: `UserContextMiddleware` (token `NameIdentifier` to `IUserContextService.UserId`), `SecurityHeadersMiddleware`. `Exceptions/ExceptionHandlerMiddleware` maps domain exceptions to 404/403/401/409/422/423/400/500.
- `ServiceInstallers/`: MediatR, Swagger, rate limiter (global 100/min per address; `auth` policy 10/min for sign-in and reset; `token` policy 20/min for packet and referee links).

## Anonymous routes (all rate-limited)

`POST auth/login`, `POST auth/password/forgot`, `POST auth/password/reset`, `GET reference/form/{token}`, `POST reference/form`, `GET packet/{token}`.

## Not anonymous, but note

`GET auth/me` (`CurrentUserModel`) returns the signed-in caller's role, display name, seat role and permission list, read from the database. The website uses it to hide actions the server would refuse; the server still refuses them. A deactivated seat gets 401.

## Decisions worth knowing

- Request logging omits the URL path (it logs the matched endpoint name instead), because the packet and referee tokens are in the path. Do not add `RequestPath` back to the Serilog template.
- CORS allows only `Cors:AllowedOrigins`; empty means no cross-origin access. There is no allow-any fallback because this API holds credential data.
- `Jwt:SigningKey` and `Jwt:Audience` must be set or the API refuses to start. `ExpirationDays` defaults to 1 here (the reference solution uses 30).
- `MonitoringWorker` is registered here; it does nothing unless `Monitoring:Enabled` is true. Documents go to `DocumentStore:RootPath` on disk.
- `NpiData:BaseUrl` empty selects the null gateway: every NPI look-up reports "not found" and exclusion checks go to manual review.
- Success statuses: actions named `Create...` are documented as 201 by the convention but return `Ok` (200), as the reference solution does. Decide before the contract is committed (step 14, `ApiSpecTest`).

## Known gaps / verification status

- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).
- **Unverified generated names.** Controllers call generator output by assumed name, e.g. `FindClinicianQuery`, `ForClinicianPacketQuery`, `RequestResetPasswordCommand` (namespace `Features.Password.Commands`), `LoginAuthCommand`. The rule is `{OverrideOrMethod}{Feature}{Query|Command}` with Feature = interface name minus `I` and `Service`; check against the real build.
- **Partner standing:** `GET standing/npi/{npi}` is for other systems (the job board badge). No JWT: `[ApiKey]` checks `X-Api-Key` against `PartnerApi:Keys` (name + key, keys under 32 characters ignored, none configured = always 401), under its own `partner` rate-limit policy (default 300/min per address). It returns one word and counts (`CredentialStanding`, `Total/Verified/Expiring/Blocked/Unverified`), never names, numbers, files or exclusion detail. Keys come from the environment only (`PARTNER_JOBBOARD_KEY` in the deploy compose file).
- **Packet evidence:** `GET packet/{token}/document/{credentialDocumentId}` is anonymous and rate-limited like the page view; it answers 401 for every refusal (wrong, closed, packet without evidence, file not in the packet).
- **Deployment behind a proxy:** `UseForwardedHeaders` is first in the pipeline and trusts `X-Forwarded-For`/`-Proto` only from `ForwardedHeaders:TrustedNetworks` (default: private ranges, 127.0.0.0/8, ::1). Uses .NET 10 `KnownIPNetworks`. Built; no test yet.
- Tests in `WebsiteApi.Tests` (56) and `WebsiteApi.ValidatorTests` (36) pass (27 Oct 2026). `Website/openapi.json` is the real contract written by `ApiSpecTest` in Debug; the site's `api-schema.d.ts` is generated from it. The IT host needs `appsettings.Development.json` (copy the example).
- The Hirehub integration (step 18) is not registered.
