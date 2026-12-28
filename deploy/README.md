# Deploying Credential Vault

A starting template for one Linux server running Docker. Adapt it to your own hosting.

> [!IMPORTANT]
> Credential Vault is a proof of concept. Do not put real clinician data on it.

## You need

- **Where you build:** .NET 10 SDK, Node.js 22, and access to the `Nullref.*` NuGet packages (see `src/nuget.config`)
- **On the server:** Docker with Compose, ports 80 and 443 open, and SSH access
- A domain name pointing at the server, for HTTPS

## Deploy

1. Run the script once. It builds into `deploy/out`, uploads it, then stops because the server has no settings yet.

   ```powershell
   .\deploy.ps1 -DeployHost user@server          # Windows
   ```

   ```bash
   DEPLOY_HOST=user@server bash deploy.sh        # macOS or Linux
   ```

2. On the server, in the `credentialvault` folder, copy `.env.example` to `.env`, fill it in, and run `chmod 600 .env`.
3. Run the script again. It starts PostgreSQL, applies the migrations, then starts the API and the website.

Later deploys are just step 3. The server's `.env`, database and uploaded files are kept.

## Signing in the first time

A new database has **no user accounts**, and there is no first-admin setup yet. The only built-in way to get accounts is the demo data loader, so this template currently suits demos only.

To load demo data:

> [!WARNING]
> The loader **deletes what is in the database** and creates accounts with a password that is published in this repository. Anyone who can reach the site can then sign in as admin.

1. Set `DEMO_MODE=true` in the server's `.env` and deploy with `-DemoSite` (PowerShell) or `DEMO_SITE=true` (bash).
2. Open a tunnel to the database: `ssh -L 5432:127.0.0.1:5432 user@server`
3. In another terminal, from `src`, with your server's database password:

   ```bash
   ConnectionStrings__Default="Host=localhost;Port=5432;Database=credentialvault;Username=credentialvault;Password=..." \
     dotnet run --project Nullref.CredentialVault.MockData.TestHarness
   ```

## Backups

Back up the `pgdata` and `documents` Docker volumes together.
