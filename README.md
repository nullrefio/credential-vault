<div align="center">

# Credential Vault

**Know every clinician is cleared to work. Every day, not just at onboarding.**

Verify and monitor clinician licenses, certifications and sanctions, then share one live link instead of a folder of PDFs.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![React 18](https://img.shields.io/badge/React-18-149ECA)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1)
![Status: proof of concept](https://img.shields.io/badge/status-proof%20of%20concept-C98A00)

[Screenshots](#screenshots) · [Run it locally](#run-it-locally) · [Using it](#using-it)

</div>

![Credential Vault home page](docs/screenshots/home.png)

> [!IMPORTANT]
> Credential Vault is a proof of concept, not a live service. All data shown is invented. Do not put real clinician data in it.

## What it is

Staffing agencies have to prove that each clinician is licensed, certified and not excluded, and licenses lapse long after onboarding is done. Credential Vault keeps that record current:

1. **Collect** licenses, certifications, health records, references and documents in one place per clinician.
2. **Verify** each one, against public sources where available and by a credentialer with evidence everywhere else.
3. **Watch** them, with alerts 90, 60, 30 and 7 days before expiry and scheduled exclusion checks.
4. **Place** clinicians by comparing their record with each facility's requirements: Ready, At risk or Not ready.
5. **Share** a private, expiring packet link that a hospital opens without an account.

## Screenshots

### Dashboard: what needs a person today

![Dashboard with expiring credentials, open alerts and exclusion hits](docs/screenshots/dashboard.png)

### One record per clinician

![Clinician record listing licenses and certifications with their status](docs/screenshots/clinician.png)

### Assignment readiness

Every gap is named, including a card that expires before the assignment ends.

![Assignment checklist showing one met and two outstanding requirements](docs/screenshots/assignment.png)

### The packet a hospital sees

![Public credential packet with live verification status](docs/screenshots/packet.png)

### Insights for owners and executives

![Insights dashboard with readiness, time to clear and revenue at risk](docs/screenshots/insights.png)

<details>
<summary><b>More screens</b>: verification queue, packet builder, clinician view, dark mode</summary>

#### Verification queue
![Verification queue](docs/screenshots/verification.png)

#### Building a packet
![Packet builder](docs/screenshots/packet-builder.png)

#### The clinician's own page
![My credentials page](docs/screenshots/my-credentials.png)

#### Dark mode
![Dashboard in dark mode](docs/screenshots/dashboard-dark.png)

</details>

## Features

| Area | What you get |
|---|---|
| **Records and verification** | Verification with attached evidence, nurse license monitoring, exclusion checks, reference requests, pre-fill from uploaded documents |
| **Alerts and messaging** | Expiry alerts, work queues, email and text reminders with consent and delivery status, editable templates |
| **Facilities and placements** | Requirement sets, assignment readiness, one-click requests for missing items, VMS submission, PDF and CSV reports |
| **Health, screening and forms** | Immunizations and tests, background checks and drug screens, skills checklists, policy attestations, e-signature |
| **Sharing and audit** | Expiring and revocable packet links, access log, packet PDF, audit file as of any date |
| **Owners and executives** | Insights dashboard, read-only executive seat, ROI calculator |
| **Integrations** | HireHub candidate standing, the job board badge, partner API keys |

### What is real and what is simulated

Outside services (email, SMS, Nursys, background screening, document reading, HireHub and vendor management systems) sit behind interfaces. Today they are **simulated for demo clinicians only**; a real adapter that is not configured answers "not configured" and never reports a made-up success. The job board badge also needs a change on the job board side. See the [TODO(sim) register](documentation/tech-docs/todo-sim.html) for what each one needs.

## Run it locally

### You need

- .NET 10 SDK
- Node.js 22
- PostgreSQL 17
- The `Nullref.*` NuGet packages, restored from the public feed `https://nuget.nullref.io/index.json` (already set in [`src/nuget.config`](src/nuget.config))

### 1. Start PostgreSQL

Skip this if you already have one running.

```bash
docker run -d --name credentialvault-db -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=credentialvault -p 5432:5432 postgres:17-alpine
```

### 2. Add local settings

In each of these projects under `src/`, copy the example settings file and set the connection string:

| Project | Copy | To |
|---|---|---|
| `Nullref.CredentialVault.DataStorage.Migrations` | `appsettings.development.example.json` | `appsettings.development.json` |
| `Nullref.CredentialVault.MockData.TestHarness` | `appsettings.development.example.json` | `appsettings.development.json` |
| `Nullref.CredentialVault.WebsiteApi` | `appsettings.Development.example.json` | `appsettings.Development.json` |

### 3. Create the database and load demo data

```bash
cd src
dotnet run --project Nullref.CredentialVault.DataStorage.Migrations
dotnet run --project Nullref.CredentialVault.MockData.TestHarness
```

> [!WARNING]
> The demo data loader **purges the database** by default. Point it only at a database you can throw away.

### 4. Start the API

```bash
dotnet run --project Nullref.CredentialVault.WebsiteApi
```

The API listens on `http://localhost:6250`, with Swagger at `/api/swagger`.

### 5. Start the website

In a second terminal:

```bash
cd src/Nullref.CredentialVault.Website
npm ci
npm run dev
```

Open <http://localhost:5694>.

## Using it

The demo data includes an account for each role. In demo mode the sign-in page has one-click buttons for them.

| Role | Try this |
|---|---|
| Admin | Everything, including staff seats |
| Credentialer | Work the verification queue and attach evidence |
| Recruiter | Manage clinicians and build a packet |
| Executive | Read the Insights dashboard |
| Viewer | Look around, read-only |
| Clinician | See what is missing, upload renewals, sign |

> [!CAUTION]
> Never leave the demo accounts enabled on a server holding anything but demo data. For a real deployment, build the website with `VITE_DEMO_MODE=false` and do not load the demo data.

### A five-minute tour

1. Sign in as **Admin** and read the **Dashboard**.
2. Open a clinician, then **Verify** a credential and attach the evidence.
3. Open **Assignments** to see who is not ready, and why.
4. Under **Packets**, pick verified items and create a link.
5. Open that link in a private window to see what the hospital sees.

## How it is built

```mermaid
flowchart LR
    Web["React 18 + Vite website"] -->|REST| Api["ASP.NET Core API (.NET 10)"]
    Api --> Services["Feature services and recurring jobs"]
    Services --> Db[("PostgreSQL 17")]
    Services --> Integrations["Integrations: licensing, exclusions, messaging, screening, documents, HireHub, VMS"]
```

| Path | Contents |
|---|---|
| [`src/`](src/) | .NET solution and the website |
| [`documentation/`](documentation/) | Feature tour and technical notes (HTML) |
| [`docs/`](docs/) | Specs and source research |
| [`demo/`](demo/) | Scripted demo video pipeline |
| [`deploy/`](deploy/) | Template Docker deployment, see its [README](deploy/README.md) |

## Testing

```bash
# backend
cd src
dotnet test CredentialVault.slnx

# website: API client check, types, lint, unit tests, build
cd Nullref.CredentialVault.Website
npm run verify

# browser tests against an in-memory API, no backend or database needed
npm run test:e2e:install
npm run test:e2e
```

The browser tests prove the website, not the API. The live suite (`npm run test:e2e:live`) needs the real API and database and has not been run yet.

---

<sub>Screenshots use invented demo data, captured from the website running against its in-memory test API.</sub>

## License

Copyright (c) 2026 Chris Davis. Free for noncommercial use under the [PolyForm Noncommercial License 1.0.0](LICENSE).
All other rights are reserved. **For commercial use, contact Chris Davis at [cdavis@nullref.io](mailto:cdavis@nullref.io).**
