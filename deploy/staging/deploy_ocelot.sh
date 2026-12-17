#!/bin/bash

set -euo pipefail

# Deployment configuration
RUNNER_DEMO_SOURCE_ROOT="/opt/adnc/src/Gateways/Ocelot"
PUBLISH_PATH="bin/Release/net10.0/linux-x64/publish"

OCELOT_IMAGE_NAME="adnc-gateway-ocelot"
OCELOT_PROJECT_PATH=""
OCELOT_START_FILE="Adnc.Gateway.Ocelot.dll"

if [[ "${SKIP_PUBLISH:-false}" != "true" ]]; then
  # Publish the gateway solution
  SOLUTION_FILE="${RUNNER_DEMO_SOURCE_ROOT}/Adnc.Ocelot.sln"
  dotnet restore "$SOLUTION_FILE" --runtime linux-x64
  dotnet publish "$SOLUTION_FILE" --configuration Release --runtime linux-x64 --self-contained false --no-restore
fi

# Function to build the image
build_image() {
  local IMAGE_NAME=$1
  local PROJECT_PATH=$2
  local START_FILE=$3
  local TARGET_DIR="${RUNNER_DEMO_SOURCE_ROOT}/${PROJECT_PATH}/${PUBLISH_PATH}"

  echo "--- Building image: ${IMAGE_NAME} ---"
  if [[ ! -f "${TARGET_DIR}/${START_FILE}" ]]; then
    echo "Published application not found: ${TARGET_DIR}/${START_FILE}" >&2
    exit 1
  fi

  cd "$TARGET_DIR"

  echo "Current directory --- ${PWD}"

  # Create the Dockerfile
  cat <<EOF > Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
COPY . /app
ENTRYPOINT [ "dotnet", "$START_FILE" ]
EOF

  echo "Building image: $IMAGE_NAME"
  docker build . --file Dockerfile --tag "$IMAGE_NAME"

  local IMAGE_ID
  IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')
  echo "IMAGE_ID: $IMAGE_ID"

  local VERSION
  VERSION=$(date +%s)
  docker tag "$IMAGE_NAME" "$IMAGE_ID:$VERSION"
  echo "Docker tag version $IMAGE_ID:$VERSION"

  docker tag "$IMAGE_ID:$VERSION" "$IMAGE_ID:latest"
  echo "Docker tag latest $IMAGE_ID:latest"

  # Stop and remove old containers
  local CONTAINER_IDS
  local -a CONTAINER_ID_ARRAY=()
  CONTAINER_IDS=$(docker ps -aq --filter "name=${IMAGE_ID}" --format "{{.ID}}")
  if [[ -n "$CONTAINER_IDS" ]]; then
    mapfile -t CONTAINER_ID_ARRAY <<< "$CONTAINER_IDS"
    docker rm -f "${CONTAINER_ID_ARRAY[@]}"
    echo "Removed containers $CONTAINER_IDS"
  fi
}

# Function to remove containers/images
remove_container_image() {
  local IMAGE_NAME=$1
  local IMAGE_ID
  IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')

  # Remove old version tags but keep latest.
  local IMAGE_LIST
  IMAGE_LIST=$(docker images --filter=reference="${IMAGE_NAME}" --format "{{.Tag}}")
  if [[ -n "$IMAGE_LIST" ]]; then
    while IFS= read -r IMAGE_TAG; do
      if [[ "$IMAGE_TAG" != "latest" && "$IMAGE_TAG" != "<none>" ]]; then
        local IMAGE_FULL_NAME="${IMAGE_ID}:${IMAGE_TAG}"
        echo "Deleting old image $IMAGE_FULL_NAME ..."
        docker rmi -f "$IMAGE_FULL_NAME"
      fi
    done <<< "$IMAGE_LIST"
  else
    echo "No existing image tags for ${IMAGE_ID}; skipping cleanup."
  fi
}

# Function to deploy the image
deploy_image() {
  local IMAGE_NAME=$1
  local IMAGE_ID
  IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')

  echo "--- Deploying image: ${IMAGE_NAME} ---"

  # Run the new container
  # -e ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=SkyAPM.Agent.AspNetCore
  # -e SKYWALKING__SERVICENAME="${IMAGE_ID}"
  # -m 100M \
  docker run \
    -d \
    --name="${IMAGE_ID}-${RANDOM}" \
    --restart unless-stopped \
    --network adnc_network_main \
    --ip 172.80.0.198 \
    -p 5000:8080 \
    -e ASPNETCORE_ENVIRONMENT=Staging \
    -e TZ=Asia/Shanghai \
    "${IMAGE_ID}:latest"
  echo "Started new container $IMAGE_ID"
}

# adnc-gateway-ocelot
remove_container_image "$OCELOT_IMAGE_NAME"
build_image "$OCELOT_IMAGE_NAME" "$OCELOT_PROJECT_PATH" "$OCELOT_START_FILE"
deploy_image "$OCELOT_IMAGE_NAME"
