# AGENTS.md

## What this is

`Nullref.CredentialVault.Integrations.DocumentReading`: the document reading seam. `IDocumentExtractor` reads a license, certificate or immunization record and returns an `ExtractionResult` of `ExtractedField`s with confidences; it never throws. The product reads through `Services.Core/Features/Extraction`, which calls this and stores the result for a person to confirm.

Master rules: [`../AGENTS.md`](../AGENTS.md). Plan: `../../PLAN-EXPANSION.md` section 0.1 (the simulation seam).

## Layout

- `Services/DocumentExtractor.cs`: `IDocumentExtractor`, `DocuparseDocumentExtractor` (real adapter, answers NotConfigured), `SimulatedDocumentExtractor`, and the `[ScopedLifetime]` dispatcher `DocumentExtractor` (`Simulation:DocumentReading`).
- `Models/DocumentReadingModels.cs`: `ExtractionRequest`, `ExtractionResult`, `ExtractedField`. Vendor-side shapes, not API models: they never implement `IModel` and never cross a controller (standards section 22).

## Rules

- **One registration per interface.** The dispatcher is the only `[ScopedLifetime]` class; the real and simulated adapters are built by it.
- The simulated extractor reads demo file names such as `license-TX-RN-123456-2027-08-31.pdf` and `bls-2027-03-01.pdf`, for demo clinicians only (plan 0.1.6). It must never read a real person's file.
- Nothing read is trusted: a person confirms every value before a credential is written.
- The real adapter returns NotConfigured and logs at Warning. The spot is marked `TODO(sim)`; `grep -r "TODO(sim)"` is the register.

## Tests

Covered through `Nullref.CredentialVault.DataStorage.Services.Core.Tests`; this project has no test project of its own.

## Known gaps / verification status

- Built and tested 27 Oct 2026 (see `src/AGENTS.md`).
- `TODO(sim)`: `DocuparseDocumentExtractor` needs Nullref.Docuparse for text PDFs plus OCR for photos, and field rules for licenses, certificates and immunization records. Not built.
