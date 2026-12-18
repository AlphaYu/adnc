#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPOSITORY_ROOT="$(cd -- "${SCRIPT_DIR}/../.." && pwd)"
SOLUTION_FILE="${REPOSITORY_ROOT}/src/Adnc.Microservices.sln"

dotnet restore "$SOLUTION_FILE" --runtime linux-x64
dotnet publish "$SOLUTION_FILE" --configuration Release --runtime linux-x64 --self-contained false --no-restore

SKIP_PUBLISH=true bash "${SCRIPT_DIR}/deploy_demo.sh"
SKIP_PUBLISH=true bash "${SCRIPT_DIR}/deploy_ocelot.sh"
