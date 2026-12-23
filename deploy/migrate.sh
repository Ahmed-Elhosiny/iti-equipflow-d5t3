#!/usr/bin/env bash
# Applies EF Core migrations and seeds the baseline data.
#
#   ./deploy/migrate.sh
#
# The API's --seed switch is the only migrate path in this repo: DatabaseSeeder
# runs the migrations, creates the pgvector extension, and then seeds equipment,
# budgets, users and the document corpus. Each seed step is skipped when its table
# already has rows, so running this again on a live database is safe.
#
# Embeddings are generated during the seed, so the ollama container must be up and
# must have already pulled the embedding model (docker compose up starts ollama-init).

set -euo pipefail

COMPOSE_FILE="${COMPOSE_FILE:-deploy/docker-compose.prod.yml}"
ENV_FILE="${ENV_FILE:-deploy/.env}"

if [ ! -f "$ENV_FILE" ]; then
  echo "Missing $ENV_FILE" >&2
  exit 1
fi

echo "==> Applying migrations and seeding (this embeds the whole corpus; expect a few minutes)"
docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" run --rm --no-deps api --seed
echo "==> Done. The API container keeps running; restart it if it started before the schema existed:"
echo "    docker compose --env-file $ENV_FILE -f $COMPOSE_FILE up -d --force-recreate api"
