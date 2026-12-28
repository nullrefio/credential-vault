# Release 1: A + B + C + D

Taken from `PLAN-EXPANSION.md` (the plan holds the full step text; this spec locks scope for the release).

## Locked decisions
E1 SMTP, E2 Twilio, E3 PDF library check, E4 Executive role, E5 bill rate per assignment, E10 compact list as a lookup table (see plan section 1). Simulation seams and the 0.1 safety guard apply to every outside service.

## Scope
The executive story: messages, assignments, insights, roi. Parts: A + B + C + D. Re-record the Walkthrough, the only video (part K).

## Out of scope
Weekly owner digest, paid sources (NPDB, ABMS, DEA, CAQH), payer enrollment, multi-tenancy.

## Steps
See the plan: sections for each part in this release, in order. One migration per part, one commit per step.

## Tests
Per plan part L: service tests, `*ControllerIT` with 401 and 403, validator tests, website unit and mocked e2e.

## Done when
The plan's "Done when" line for each part holds, `dotnet build`/`dotnet test` and `npm run verify` pass, `ROADMAP.md` and `PROGRESS.md` are updated.
