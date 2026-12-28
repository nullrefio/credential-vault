# Builds Credential Vault into deploy\out and, if -DeployHost is given, uploads it and starts it with Docker Compose.
#
#   .\deploy.ps1                                   build only
#   .\deploy.ps1 -DeployHost user@server           build and deploy
param(
    [string]$DeployHost,
    [string]$DeployDir = "credentialvault",
    [string]$SshKey,
    [switch]$DemoSite
)
$ErrorActionPreference = "Stop"

function Check($what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)" } }

$src = Join-Path $PSScriptRoot "..\src"
$web = Join-Path $src "Nullref.CredentialVault.Website"
$out = Join-Path $PSScriptRoot "out"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory $out | Out-Null

# global.json and nuget.config live in src, so publish from there.
Push-Location $src
try {
    dotnet publish Nullref.CredentialVault.WebsiteApi -c Release -o "$out\api"; Check "API publish"
    dotnet publish Nullref.CredentialVault.DataStorage.Migrations -c Release -o "$out\migrations"; Check "Migrations publish"
} finally { Pop-Location }
# Developer settings must never reach a server.
Remove-Item "$out\api\appsettings.Development*.json", "$out\migrations\appsettings.development*.json" -ErrorAction SilentlyContinue

Push-Location $web
try {
    npm ci; Check "npm ci"
    $env:VITE_DEMO_MODE = if ($DemoSite) { "true" } else { "false" }
    npm run build; Check "Website build"
} finally {
    Remove-Item Env:VITE_DEMO_MODE -ErrorAction SilentlyContinue
    Pop-Location
}
Copy-Item "$web\dist" "$out\dist" -Recurse
foreach ($file in "docker-compose.yml", "Dockerfile.api", "Dockerfile.migrations", "Caddyfile", ".env.example") {
    Copy-Item (Join-Path $PSScriptRoot $file) $out
}

if (-not $DeployHost) { Write-Host "Built into $out. Pass -DeployHost to deploy."; return }

$sshArgs = @()
if ($SshKey) { $sshArgs = @("-i", $SshKey) }

# A single archive over scp: PowerShell pipes would corrupt binary data.
$archive = Join-Path $PSScriptRoot "out.tar.gz"
tar -czf $archive -C $out .; Check "Archive"
ssh @sshArgs $DeployHost "mkdir -p '$DeployDir' && cd '$DeployDir' && rm -rf ./api ./migrations ./dist"; Check "Remote cleanup"
scp @sshArgs $archive "${DeployHost}:$DeployDir/out.tar.gz"; Check "Upload"
Remove-Item $archive
ssh @sshArgs $DeployHost "cd '$DeployDir' && tar -xzf out.tar.gz && rm out.tar.gz"; Check "Unpack"
ssh @sshArgs $DeployHost "cd '$DeployDir' && test -f .env"
if ($LASTEXITCODE -ne 0) { throw "Create $DeployDir/.env on the server from .env.example, then run this again." }
ssh @sshArgs $DeployHost "cd '$DeployDir' && docker compose up -d --build --force-recreate && docker compose ps"; Check "Start"
