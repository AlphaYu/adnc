#!/bin/bash

# Deployment configuration
RUNNER_SOURCE_ROOT="/opt/adnc/src"
RUNNER_DEMO_SOURCE_ROOT="${RUNNER_SOURCE_ROOT}/Demos/Microservices"
PUBLISH_PATH="bin/Release/net10.0/linux-x64/publish"

ADMIN_IMAGE_NAME="adnc-demo-admin-api"
ADMIN_PROJECT_PATH="Admin/Api"
ADMIN_START_FILE="Adnc.Demo.Admin.Api.dll"

MAINT_IMAGE_NAME="adnc-demo-maint-api"
MAINT_PROJECT_PATH="Maint/Api"
MAINT_START_FILE="Adnc.Demo.Maint.Api.dll"

CUST_IMAGE_NAME="adnc-demo-cust-api"
CUST_PROJECT_PATH="Cust/Api"
CUST_START_FILE="Adnc.Demo.Cust.Api.dll"

# Function to stop the script on failure
check_error() {
  if [ $? -ne 0 ]; then
    echo "Error: $1 failed!"
    exit 1
  fi
}

if [[ "${SKIP_PUBLISH:-false}" != "true" ]]; then
  # Publish microservices
  SOLUTION_FILE="${RUNNER_SOURCE_ROOT}/Adnc.Microservices.sln"
  dotnet restore "$SOLUTION_FILE" --runtime linux-x64
  check_error "dotnet restore $SOLUTION_FILE"

  dotnet publish "$SOLUTION_FILE" --configuration Release --runtime linux-x64 --self-contained false --no-restore
  check_error "dotnet publish $SOLUTION_FILE"
fi

# Function to build the image
build_and_push_image() {
  local IMAGE_NAME=$1
  local PROJECT_PATH=$2
  local START_FILE=$3

  echo "--- Building image: ${IMAGE_NAME} ---"
  TARGET_DIR="${RUNNER_DEMO_SOURCE_ROOT}/${PROJECT_PATH}/${PUBLISH_PATH}"

  if [ ! -d "$TARGET_DIR" ]; then
    echo "Directory $TARGET_DIR does not exist, creating it..."
    mkdir -p "$TARGET_DIR"
    if [ $? -eq 0 ]; then
      echo "Directory $TARGET_DIR was created successfully!"
    else
      echo "Failed to create directory $TARGET_DIR!"
      exit 1
    fi
  fi

  cd "$TARGET_DIR"
  check_error "Enter directory $TARGET_DIR"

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
  check_error "Docker build $IMAGE_NAME"

  IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')
  echo "IMAGE_ID: $IMAGE_ID"

  VERSION=$(date +%s)
  docker tag "$IMAGE_NAME" "$IMAGE_ID:$VERSION"
  echo "Docker tag version $IMAGE_ID:$VERSION"
  check_error "Docker tag version $IMAGE_ID:$VERSION"

  # Stop and remove old containers
  CONTAINER_IDS=$(docker ps -a --filter "name=${IMAGE_ID}" --format "{{.ID}}")
  if [ -n "$CONTAINER_IDS" ]; then
    docker stop $CONTAINER_IDS
    echo "Stopped containers $CONTAINER_IDS"
    check_error "Stop containers $CONTAINER_IDS"

    docker rm $CONTAINER_IDS
    echo "Removed containers $CONTAINER_IDS"
    check_error "Remove containers $CONTAINER_IDS"
  fi

  docker rmi "${IMAGE_ID}:latest"

  docker tag "$IMAGE_ID:$VERSION" "${IMAGE_ID}:latest"
  echo "Docker tag latest $IMAGE_ID:latest"
  check_error "Docker tag $IMAGE_ID:latest"
}

# Function to remove containers/images
remove_container_image(){
  local IMAGE_NAME=$1
  local IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')

  # Remove old images
  # Get image IDs and tags
  # IMAGE_LIST=$(docker images --filter=reference="${IMAGE_ID}" --format "{{.ID}} {{.Repository}}:{{.Tag}}")
  IMAGE_LIST=$(docker images --filter=reference="${IMAGE_NAME}" --format "{{.Tag}}")
  # If images exist, inspect and remove them
  if [ -n "$IMAGE_LIST" ]; then
    echo "Checking and deleting old images, excluding those tagged :latest..."

    # Iterate through each image
    for IMAGE in $IMAGE_LIST; do
    echo "-----IMAGE--------- $IMAGE"
      IMAGE_TAG=$(echo $IMAGE | awk '{print $1}')  # Extract the image tag

      IMAGE_FULL_NAME="${IMAGE_ID}:${IMAGE_TAG}"
      echo "-----IMAGE_FULL_NAME-----: $IMAGE_FULL_NAME"

      # Check whether the image tag is :latest
      if [[ "$IMAGE_FULL_NAME" != *":latest" ]]; then
        echo "Deleting image $IMAGE_FULL_NAME ..."
        docker rmi -f $IMAGE_FULL_NAME  # Force delete
        check_error "Delete old image $IMAGE_FULL_NAME"
      else
        echo "Skipping image $IMAGE_FULL_NAME because it has the :latest tag"
      fi
    done
  else
    echo "Image $IMAGE_FULL_NAME does not exist, skipping deletion."
  fi
}

# Function to deploy the image
deploy_image() {
  local IMAGE_NAME=$1
  local IMAGE_ID=$(echo "$IMAGE_NAME" | tr '[:upper:]' '[:lower:]')

  echo "--- Deploying image: ${IMAGE_NAME} ---"

  # Run the new container
  #-e ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=SkyAPM.Agent.AspNetCore
  #-e SKYWALKING__SERVICENAME="${IMAGE_ID}"
  #-m 150M
  docker run \
    -d \
    --name="${IMAGE_ID}-${RANDOM}" \
    --network adnc_network_main \
    -e ASPNETCORE_ENVIRONMENT=Staging \
    -e TZ=Asia/Shanghai \
    "${IMAGE_ID}:latest"
  echo "Started new container $IMAGE_ID"
  check_error "Start new container $IMAGE_ID"
}

# admin-demo-admin-api
build_and_push_image "$ADMIN_IMAGE_NAME" "$ADMIN_PROJECT_PATH" "$ADMIN_START_FILE"
remove_container_image "$ADMIN_IMAGE_NAME"
deploy_image "$ADMIN_IMAGE_NAME"

# admin-demo-maint-api
build_and_push_image "$MAINT_IMAGE_NAME" "$MAINT_PROJECT_PATH" "$MAINT_START_FILE"
remove_container_image "$MAINT_IMAGE_NAME"
deploy_image "$MAINT_IMAGE_NAME"

# admin-demo-cust-api
build_and_push_image "$CUST_IMAGE_NAME" "$CUST_PROJECT_PATH" "$CUST_START_FILE"
remove_container_image "$CUST_IMAGE_NAME"
deploy_image "$CUST_IMAGE_NAME"
