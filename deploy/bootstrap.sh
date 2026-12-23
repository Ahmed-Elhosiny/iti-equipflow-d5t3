#!/usr/bin/env bash
# First-run setup for a fresh host. Idempotent: run it again after editing deploy/.env.
#
#   GHCR_USER=<github-user> GHCR_TOKEN=<read:packages PAT> ./deploy/bootstrap.sh
#   ./deploy/bootstrap.sh --up        # also pull the images and start the stack
#
# It installs Docker, creates the app directory, writes deploy/.env from the example if
# it is missing, optionally logs in to GHCR, validates the compose file, and (with --up)
# starts the stack. It never prints a secret and never writes one into the repository.

set -euo pipefail

APP_DIR="${APP_DIR:-$HOME/equipflow}"
COMPOSE_FILE="deploy/docker-compose.prod.yml"
ENV_FILE="deploy/.env"
START_STACK=0
[ "${1:-}" = "--up" ] && START_STACK=1

say() { printf '\n==> %s\n' "$*"; }

say "Checking privileges"
if [ "$(id -u)" -eq 0 ]; then
  SUDO=""
else
  if ! command -v sudo >/dev/null 2>&1; then
    echo "Need root or sudo to install Docker." >&2
    exit 1
  fi
  SUDO="sudo"
fi

say "Installing Docker if it is missing"
if ! command -v docker >/dev/null 2>&1; then
  curl -fsSL https://get.docker.com | $SUDO sh
  $SUDO systemctl enable --now docker
else
  echo "docker already installed: $(docker --version)"
fi

if ! docker compose version >/dev/null 2>&1; then
  echo "The docker compose plugin is missing; install docker-compose-plugin." >&2
  exit 1
fi

if [ -n "${SUDO}" ] && ! id -nG "$USER" | grep -qw docker; then
  say "Adding $USER to the docker group (log out and back in for it to apply)"
  $SUDO usermod -aG docker "$USER" || true
fi

say "Preparing $APP_DIR"
mkdir -p "$APP_DIR"
cd "$APP_DIR"
if [ ! -f "$COMPOSE_FILE" ]; then
  echo "Missing $APP_DIR/$COMPOSE_FILE: deploy it from the repository first" >&2
  echo "(the CD workflow rsyncs deploy/ before it runs; or scp it by hand)." >&2
  exit 1
fi

if [ ! -f "$ENV_FILE" ]; then
  if [ -f "deploy/env.prod.example" ]; then
    cp deploy/env.prod.example "$ENV_FILE"
    chmod 600 "$ENV_FILE"
    echo "Wrote $ENV_FILE from the example. Fill it in, then run this script again." >&2
    exit 1
  fi
  echo "Missing $ENV_FILE" >&2
  exit 1
fi
chmod 600 "$ENV_FILE"

if [ -n "${GHCR_USER:-}" ] && [ -n "${GHCR_TOKEN:-}" ]; then
  say "Logging in to GHCR"
  printf '%s' "$GHCR_TOKEN" | docker login ghcr.io -u "$GHCR_USER" --password-stdin >/dev/null
  echo "Logged in to ghcr.io as $GHCR_USER"
else
  echo "GHCR_USER/GHCR_TOKEN not set: skipping login. That is fine only if the image package is public."
fi

say "Validating the compose file"
docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" config --quiet
echo "compose file is valid"

if [ "$START_STACK" -eq 1 ]; then
  say "Pulling images and starting the stack"
  docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" pull
  docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" up -d
  say "Next: ./deploy/migrate.sh (first run only), then check https://\$API_DOMAIN/health/live"
fi
