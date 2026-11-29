#!/usr/bin/env bash
# Deploys the artifact of publish-deployment.ps1 on the machine it runs on. Needs docker and docker compose.
# Usage: bash deploy.sh [env-file], defaults to .env.Production. Run with bash, the copy step does not keep the
# executable bit, so ./deploy.sh may report permission denied.
set -euo pipefail
cd "$(dirname "$0")"
env_file="${1:-.env.Production}"

# A registry build ships no images/, the stack pulls them there
if [ -d images ]; then
  for archive in images/*.tar; do
    echo "loading ${archive}"
    docker load -i "${archive}"
  done
fi

docker compose -f docker-compose.yaml --env-file "${env_file}" up -d --remove-orphans
