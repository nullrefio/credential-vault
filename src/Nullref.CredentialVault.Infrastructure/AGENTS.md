# AGENTS.md

## What this is

`Nullref.CredentialVault.Infrastructure`: Cross-cutting code with no EF dependency.

Master rules: [`../AGENTS.md`](../AGENTS.md). The coding standard is `C:\code\standards.md`.

## Known gaps / verification status

- Copied from the reference solution with namespaces renamed: `PasswordHasher`, `PasswordPolicy`, `SecureToken`, `JwtSettings`, `AutoTrimAttribute`, `ValidatableObjectExtensions`, `ModelMaxLengthValues`, `ConfigurationProviders/` (`StandardConfig`).
- Step 7 added `IDocumentStore` + `DiskDocumentStore` (`DocumentStoreSettings.RootPath`), `NpiNumber.IsValid`, `ValidationFailure.For`, and restored `HtmlUtilityExtensions` (`HtmlSanitizer` pinned again).
- No `Infrastructure.Tests` yet.
- Built and tested on 27 Oct 2026: the owner confirmed `dotnet build`, `dotnet test` and the website checks pass on their machine, and it was rebuilt in a Linux workspace (.NET 10.0.403): Infrastructure.Tests 17, Integrations.Hirehub.Tests 18, DataStorage.Services.Core.Tests 208, WebsiteApi.Tests 56 and WebsiteApi.ValidatorTests 36 passed. Postgres behaviour is not proved by these (in-memory provider).

## Reports (Part E1)

- `Reports/` holds the layout-free `ReportDocument` (title, sections of paragraphs and one table each), `IPdfRenderer` and its only implementation `QuestPdfRenderer`, and `ReportCsv` with `CsvFormulaSanitizer`. To change PDF library, replace `QuestPdfRenderer` only.
- QuestPDF's Community licence is free below US$1M annual revenue. The owner must confirm that applies before production (PLAN-EXPANSION decision E3). The in-house `pdf-generator` was checked on 27 Oct 2026: it is a package on another private feed and needs an Aspose licence, so it is not usable here.
- The PDF footer prints the SHA-256 of the report's content (`ReportDocument.ContentHash`), not of the file: a file cannot contain its own hash. The hash of the finished file is in the `report_export` row.
- CSV: every field is quoted and sanitised. The standard asks for the shared `CsvDataExportService` base; it is not in the package feed available to this repo, so `ReportCsv` follows the same rules by hand (sanitise every cell, never string concatenation). Swap it in if the base becomes available.
- `ReportSettings.AgencyName` (`Reports:AgencyName`) is the letterhead name.
- Files at rest (Part G): `EncryptedDocumentStore` wraps `DiskDocumentStore` and encrypts every file with AES-256-GCM, one random key per file wrapped by `Documents:EncryptionKey` (`openssl rand -base64 32`; the plan's name, in its own `Documents` section, not under `DocumentStore`). An empty key passes bytes through, for a developer machine only; set one on every shared environment. Files stored before the key was set still read, and the `EncryptExistingDocuments` data migration (added only when a key is configured) encrypts them. `IDocumentStore.Replace` exists for that. Losing the key loses the files: back it up with the database.
