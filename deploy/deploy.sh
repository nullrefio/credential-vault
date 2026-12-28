#!/usr/bin/env bash
# Builds Credential Vault into deploy/out and, if DEPLOY_HOST is set, uploads it and starts it with Docker Compose.
#
#   bash deploy.sh                                   build only
#   DEPLOY_HOST=user@server bash deploy.sh           build and deploy
#
# Optional: DEPLOY_DIR (default "credentialvault"), SSH_KEY (path to a private key), DEMO_SITE=true (website demo mode).
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
src="$here/../src"
out="${here:?}/out"
dir="${DEPLOY_DIR:-credentialvault}"

rm -rf "${out:?}"
mkdir -p "$out"

# global.json and nuget.config live in src, so publish from there.
(
  cd "$src"
  dotnet publish Nullref.CredentialVault.WebsiteApi -c Release -o "$out/api"
  dotnet publish Nullref.CredentialVault.DataStorage.Migrations -c Release -o "$out/migrations"
)
# Developer settings must never reach a server.
rm -f "${out:?}"/{api,migrations}/appsettings.[Dd]evelopment*.json

(
  cd "$src/Nullref.CredentialVault.Website"
  npm ci
  VITE_DEMO_MODE="${DEMO_SITE:-false}" npm run build
)
cp -r "$src/Nullref.CredentialVault.Website/dist" "$out/dist"
cp "$here"/{docker-compose.yml,Dockerfile.api,Dockerfile.migrations,Caddyfile,.env.example} "$out/"

if [ -z "${DEPLOY_HOST:-}" ]; then
  echo "Built into $out. Set DEPLOY_HOST to deploy."
  exit 0
fi

ssh_opts=()
[ -n "${SSH_KEY:-}" ] && ssh_opts=(-i "$SSH_KEY")
remote() { ssh ${ssh_opts[@]+"${ssh_opts[@]}"} "$DEPLOY_HOST" "$1"; }

# Replace the published files; the server's .env and the Docker volumes are left alone.
remote "mkdir -p '$dir' && cd '$dir' && rm -rf ./api ./migrations ./dist"
tar -czf - -C "$out" . | remote "tar -xzf - -C '$dir'"
remote "cd '$dir' && test -f .env" || { echo "Create $dir/.env on the server from .env.example, then run this again."; exit 1; }
remote "cd '$dir' && docker compose up -d --build --force-recreate && docker compose ps"
