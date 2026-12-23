# EquipFlow — Industrial Maintenance Copilot (D5T3)

> **ITI Technical Instructor Assessment**
> **Assigned Variant:** D5T3 (Domain: Industrial Field Maintenance | Twist: Cost Governor)
> **Variant Derivation:** Domain D5 = (National ID last two digits) mod 7 | Twist T3 = (Sum of all National ID digits) mod 8.

An AI-powered equipment maintenance assistant for EquipTech Manufacturing. It ingests technical documentation, answers questions with verifiable citations, and executes a multi-step diagnostic workflow through a team of specialised AI agents — while a human approves anything consequential (an Engineer decides what the crew raises, a Supervisor decides what an Engineer raises, and nobody decides their own) and a Cost Governor enforces per-user budgets.

---

## 🏗️ Architecture

EquipFlow follows **Clean Architecture** with strict layer separation and CQRS at the Application layer.

```text
┌────────────────────────────────────────────────────────┐
│  WebApi (Composition Root, Minimal APIs)               │
├────────────────────────────────────────────────────────┤
│  Agentic Coordination Layer                            │
│  (Orchestrator · Cost Governor · Agent Registry)       │
├────────────────────────────────────────────────────────┤
│  Application Layer (CQRS)                              │
│  Commands · Queries · Handlers · Ports (Interfaces)    │
├────────────────────────────────────────────────────────┤
│  Domain Layer (Pure)                                   │
│  WorkOrder · SafetyPrerequisite · ApprovalAction       │
│  State Machine + Business Rules                        │
├────────────────────────────────────────────────────────┤
│  Infrastructure Layer (Adapters)                       │
│  EF Core · pgvector · LLM Providers · Document Ingestion│
└────────────────────────────────────────────────────────┘
```

**Non-negotiable rule:** The Domain and Application layers have zero dependencies on any LLM SDK, vector-store SDK, or web framework. Swapping the LLM provider requires configuration plus one adapter — not changes to business logic.

---

## 🤖 LLM Provider Abstraction

The system implements a provider-agnostic LLM abstraction (`ILLMGenerationPort`) with three working implementations, selectable by configuration with a documented fallback chain.

| Provider | Completion | Streaming | Tool Calling | Purpose |
|----------|:----------:|:---------:|:------------:|---------|
| **OpenAI** | ✅ | ✅ | ✅ | Primary hosted API provider |
| **Ollama** | ✅ | ✅ | ✅ | Local/alternative provider (free, offline-capable) |
| **Mock** | ✅ | ✅ | — | Deterministic testing without live LLM calls |

### Provider Selection & Fallback

Providers are registered as **.NET Keyed Services** and resolved dynamically via `ILLMProviderFactory`. The chain a request is tried against is exactly what configuration names: `Llm:DefaultProvider`, then `Llm:FallbackProvider` if one is set. Nothing routes a request to a specific model yet, so the router's answer is only used to price a reservation. When the estimate does not fit what is left, `CostGovernorService` asks `BudgetAwareModelRouter` for a cheaper route and reserves at that rate. The router's cascade runs from the expensive model down to `gpt-4o-mini` and stops there: there is no free step, because a zero-cost route reserved successfully against an exhausted allowance and let the run go ahead, with the real cost arriving after the answer had been produced. If no cheaper route exists, or it does not fit either, the run is refused before any model call. `docs/SYSTEM-DESIGN.md` section 5.1 describes the conditions.

A provider that is configured but cannot run stops the API at startup with a message naming the setting to fix. It is never silently replaced by another provider.

### Choosing an LLM provider

Pick one of these two paths before the first run. Anything else stops at startup on purpose.

**Path A - a hosted model.** Set a real OpenAI key. User secrets keep it out of the repository:

```bash
dotnet user-secrets set "Llm:OpenAI:ApiKey" "<your key>" --project src/WebApi
dotnet user-secrets set "Llm:DefaultProvider" "OpenAI" --project src/WebApi
```

User secrets are loaded in the Development environment only. Everywhere else, set the same two values as environment variables: `Llm__OpenAI__ApiKey` and `Llm__DefaultProvider`.

**Path B - no key at all.** Run on the deterministic mock:

```bash
dotnet user-secrets set "Llm:Mock:Enabled" "true" --project src/WebApi
dotnet user-secrets set "Llm:DefaultProvider" "Mock" --project src/WebApi
```

The mock returns fixed, canned completions. It is for checking that the wiring works end to end, not for judging answer quality: no grounded answer can come from it, so `/api/ai/analyze` answers 503 rather than a fabricated diagnosis and `/api/chat/ask` refuses a mock completion. Run the demo path on Path A or on the Docker stack. Embeddings are always served by Ollama, whatever the chat provider is, so Ollama must be running with `mxbai-embed-large` pulled even on this path.

The Docker stack in `docker-compose.yml` needs neither choice: it runs chat on the containerised Ollama and pulls `qwen2.5:7b-instruct` and `mxbai-embed-large` on first start, so it needs no key. The Docker containers do not read `.env`; their settings live in `docker-compose.yml`.

---

## 📋 Current Implementation Status

| Capability | Status | Notes |
|---|---|---|
| Clean Architecture + CQRS | ✅ Implemented | Strict layer separation, MediatR |
| Work Order Lifecycle | ✅ Implemented | Draft → PendingApproval → Approved/Rejected → Dispatched |
| Safety Prerequisites | ✅ Implemented | Structural enforcement: submission is refused until every mandatory prerequisite is complete, and dispatch is only reachable from Approved |
| Approval Gate | ✅ Implemented | Routed: an Engineer's order goes to a Supervisor, everything else to an Engineer, nobody decides their own; fully audited |
| Cost Governor Core | ✅ Implemented | Per-user budgets, config-driven pre-flight, hard cut-off |
| Per-Step Budget Enforcement | ✅ Implemented | Pre-flight and reconciliation before/after *each* agent step (ADR-004) |
| RAG Foundation | ✅ Implemented | Document ingestion, structure-aware chunking (ADR-002), embeddings |
| RAG Retrieval | ✅ Implemented | Hybrid search (dense + keyword), RRF fusion, citations |
| LLM Provider Abstraction | ✅ Implemented | OpenAI + Ollama + Mock, streaming & tool-calling support |
| Multi-Agent Workflow | ✅ Implemented | Symptom Matcher · Diagnostic Planner · Work Order Generator |
| Observability & Attribution | ✅ Implemented | Genuine per-step cost/model attribution in event store (AGENT-DESIGN §8) |
| Evaluation Harness | ✅ Implemented | 46-case golden set run against the live API; results in `docs/EVALUATION.md` |
| Docker & Seed | ✅ Implemented | One-command local runtime with baseline data |

---

## 🚀 Quick Start

EquipFlow is fully containerized. You can run the entire stack (API, PostgreSQL 18 + pgvector) and seed baseline data using Docker Compose.

### Prerequisites
- Docker & Docker Compose
- Ollama running locally with `mxbai-embed-large` pulled, if you run the API outside Docker. Every embedding goes through Ollama whatever the chat provider is; the Docker stack starts its own and pulls what it needs.

### 1. Environment Setup
Nothing to configure for the Docker stack: it runs chat on the containerised Ollama and pulls the models it needs. To use a hosted model instead, set `Llm__OpenAI__ApiKey` and `Llm__DefaultProvider: OpenAI` in the `api` service's environment in `docker-compose.yml`. The stack does not read `.env`; `.env.example` documents the variables for running the API outside Docker.

Running the API directly (`dotnet run --project src/WebApi`) is the case where you must choose a provider first: see [Choosing an LLM provider](#choosing-an-llm-provider).

### 2. Start the Stack & Seed Data
The second command is what creates the schema: it applies the EF Core migrations and populates 12 equipment instances, 4 user budgets and the document corpus. Wait for it to finish before using the API, and expect the first `docker compose up -d` to spend a few minutes pulling the two Ollama models (about 5 GB).
```bash
docker compose up -d
docker compose --profile tools run --rm seed
```

### 3. Access the API
The API is now running at `http://localhost:5000`.
- **Swagger UI:** `http://localhost:5000/swagger`
- **Health Check:** `http://localhost:5000/health`
- **Demo UI:** [`Ahmed-Elhosiny/EquipFlow-UI`](https://github.com/Ahmed-Elhosiny/EquipFlow-UI). It points at `http://localhost:5036` (its `src/app/core/config.ts`), which is the port `dotnet run` uses; change that constant to `http://localhost:5000` when the API is the Docker stack.

---

## 🔐 Roles, Allowance and Refusal

Four seeded accounts, all with the password `password`:

| Account | Role | Can |
|---|---|---|
| `technician` | Technician | Ask the manuals (`/api/search`, `/api/chat/ask`, `/api/chat`), run the analysis (`/api/ai/analyze`), raise and submit work orders, ask for a higher allowance. |
| `engineer` | Engineer | The same AI and work-order access, and the decisions routed to an Engineer: every order except one an Engineer raised. |
| `manager` | Manager | Accounts (`/api/users`), the allowance (`/api/budgets`, `PUT /api/budgets/{userId}`, reviewing requests for more) and the machine registry (`POST /api/machines`). No AI, no work orders, no document ingest. |
| `supervisor` | Supervisor | Ask the manuals, decide an order an Engineer raised, dispatch and cancel, and ingest or delete documents. Not the analysis. |

Approval is routed rather than a flat role: an order an Engineer raised waits on a Supervisor, every other order waits on an Engineer, and nobody decides their own. `GET /api/workorders/pending-approvals` returns only what is waiting on the caller, which is why the queue differs by role.

**The allowance.** Each user has a dollar limit (`CostGovernor:DefaultMonthlyBudgetUsd`, seeded at $5). Before a run the governor estimates the tokens it is about to spend at the primary model's rate plus a 1.2 safety margin, reserves that against the limit, and reconciles the real cost afterwards. If the estimate does not fit what is left, it retries once at the cheaper route the router names; if that does not fit either, the run is refused before any model call with HTTP 402 and a structured body (`type: "budget_exhausted"`, `remaining_budget_usd`, `estimated_cost_usd`, `options`). There is no free route to fall back on. `GET /api/budget/me` shows what is left, `GET /api/cost/spend` the rows already spent, and a Technician or Engineer can ask for more with `POST /api/budgets/me/increase-request`, which a Manager reviews.

---

## 🧪 Testing & Evaluation Harness

EquipFlow includes an evaluation harness that measures retrieval quality, groundedness and refusal correctness against a 46-case golden set: 37 answer cases and 9 refusal cases, including adversarial, ambiguous, out-of-corpus and prompt injection cases. It runs against a live API with real Postgres, pgvector and Ollama embeddings. The current numbers, including the failures, are in [`docs/EVALUATION.md`](docs/EVALUATION.md); how to run it is in [`eval/README.md`](eval/README.md).

```bash
# Run all unit and integration tests
dotnet test

# Run the deterministic orchestration tests (wiring only, not retrieval quality)
dotnet test tests/EquipFlow.WebApi.IntegrationTests --filter "EvaluationHarnessTests"

# Run the real evaluation harness against the running stack (46 cases, real retrieval)
dotnet run --project eval/EquipFlow.Eval -c Release

# Run Cost Governor Compliance Tests
dotnet test tests/EquipFlow.IntegrationTests --filter "CostGovernorEvalTests"
```

---

## 🎬 5-Minute Demo Path

Follow this numbered script to experience every core capability of the D5T3 variant. Every call needs the token from step 1, and each role switch needs a fresh login.

1. **Authenticate:** POST to `/api/auth/login` with `{"username": "technician", "password": "password"}`. All four seeded accounts use the password `password`. Paste the `token` it returns into Swagger's **Authorize** box before anything else.
2. **Ask a Grounded Question:** POST to `/api/search` with `{"queryText": "What are the common causes of P-101 overheating?", "topK": 5}`. The answer quotes the manual passages, and each one carries its document, section and page. Ask something the corpus does not cover, `{"queryText": "What is the casing bolt torque on the K-501 compressor?"}`, and the answer is a refusal with `isRefusal: true` and the reason, not an invented figure. `/api/chat/ask` answers the same way inside a conversation; `/api/chat` runs the three-agent workflow and streams it.
3. **Run the Multi-Agent Workflow:** POST to `/api/ai/analyze` with `{"symptomDescription": "Pump P-101 is drawing 18% more current than normal and discharge pressure is low."}`. The three agents run in sequence and the response carries the draft, the plan with the passage behind every step, and the safety checklist. Nothing is saved: the API composes the draft, it does not create a work order. Send your own `X-Correlation-Id` header (a GUID) and the run is recorded under it, so step 4 can open it.
4. **Inspect the Trace:** GET `/api/runs/{runId}` with the `X-Correlation-Id` you sent in step 3; the API uses it as the run id, and if you leave the header out it generates one and echoes it back in the response header. The events show each agent's steps, the tools it called, and what each step cost. A run belongs to the user who started it, so read it before you switch accounts.
5. **Raise the Work Order and Hit the Safety Gate:** POST to `/api/workorders` with `{"title": "P-101 overheating", "symptom": "Pump P-101 is drawing 18% more current than normal and discharge pressure is low.", "equipmentName": "P-101"}`. The id comes back as a JSON string. Add a mandatory step with `POST /api/workorders/{id}/safety` and `{"description": "Isolate and lock out P-101 before inspection.", "isMandatory": true, "sortOrder": 1}`, then POST `/api/workorders/{id}/submit`. It is refused with 409, because a mandatory safety step is still open. Read the step id from `GET /api/workorders/{id}`, complete it with `POST /api/workorders/{id}/safety/{stepId}/complete`, and submit again for 204.
6. **Check the Cost Governor:** `GET /api/cost/spend` lists the rows the question and the run above wrote, with the model, the tokens and the cost of each, and `GET /api/budget/me` shows what the allowance has left. A Manager can lower the limit with `PUT /api/budgets/{userId}`, and the next ask is then refused with 402 before any model call.
7. **Act on the Approval Gate:** the order a Technician raised waits on an **Engineer**: an Engineer's own order waits on a Supervisor, and nobody decides their own. Log in as `engineer` and POST `/api/workorders/{id}/approve` (the body is optional: `{"comment": "..."}`). Then log in as `supervisor` and POST `/api/workorders/{id}/dispatch`, which stays with the Supervisor.
8. **Ingest a Document (optional, needs a PDF or DOCX of your own):** as a `Supervisor`, POST to `/api/documents` as `multipart/form-data` with the file in `file`, `type=EquipmentManual`, and optionally `equipmentId=P-101` and `productionLine=Line-1`. The document is chunked the same way the seeded corpus is: one numbered section per chunk (`1. Scope`, `2. Tools and Equipment`, ...), each chunk carrying the page it starts on and the equipment it belongs to. Posting the same file again returns the same document id instead of a duplicate. A PDF with no numbered headings is stored as one section, and a DOCX cites no page because the format carries none.

---

## 📚 Documentation & Teaching Pack

Comprehensive documentation is provided to explain the business context, system design, security controls, and evaluation results:

- **[Business Requirements Document (BRD)](docs/BRD.md)** — Context, personas, objectives, and traceability matrix.
- **[System Design Document](docs/SYSTEM-DESIGN.md)** — Target architecture, implemented MVP, ADRs, and gap table.
- **[Security Controls](docs/SECURITY.md)** — OWASP Web Top 10 and OWASP LLM Top 10 mitigations.
- **[Evaluation Report](docs/EVALUATION.md)** — Golden set baseline metrics, retrieval hit-rate, and refusal correctness.
- **[Agentic Workflow](docs/AGENTIC-WORKFLOW.md)** — Sequential supervisor orchestration, agent contracts, and tool dispatch.
- **[AI Usage Log](docs/AI-USAGE-LOG.md)** — Honest log of AI delegation, verification, and mistakes during development.
- **[Architecture & ADRs](docs/architecture/)** — C4 diagrams and Architecture Decision Records.
- **[Teaching Pack](teaching/)** — 90-minute post-graduate session slides, hands-on lab sheet, and common trainee mistakes.

---

## 🛠️ Tech Stack

| Layer | Technology | Version |
|---|---|---|
| Runtime | .NET | 10 LTS |
| Web Framework | ASP.NET Core Minimal APIs | 10.x |
| ORM | EF Core | 10.x |
| Database | PostgreSQL | 18 |
| Vector Search | pgvector | latest |
| LLM Abstraction | Custom `ILLMGenerationPort` | — |
| Telemetry | Custom Event/Trace Store (PostgreSQL + JSONB) | — |
| Testing | xUnit + NSubstitute + Testcontainers | latest |

---

## 🚢 Deployment (CI/CD and infrastructure as code)

The repository ships its delivery pipeline: GitHub Actions builds and publishes the image,
and a compose stack with TLS is what runs it on a host. Nothing here is a manual deploy.

### What happens on a push to main

1. `CI` (`.github/workflows/ci.yaml`) restores, builds and tests the solution and runs TruffleHog.
2. `CD` (`.github/workflows/cd.yml`) runs when `CI` succeeds on `main`. It builds the root
   `Dockerfile` and pushes `ghcr.io/<owner>/iti-equipflow-d5t3/api:<commit-sha>` and `:latest`.
   This job needs no secrets, so it runs on any clone.
3. The `deploy` job then runs **only if** the `production` environment holds `DEPLOY_HOST` and
   `DEPLOY_SSH_KEY`. Without them the run stays green and its summary says the deploy was skipped.

You can also run it by hand: **Actions → CD → Run workflow**, optionally passing a commit SHA and
ticking `run_migrations`.

### Secrets and variables (the `production` environment)

| Name | Kind | Required | Purpose |
|---|---|---|---|
| `DEPLOY_HOST` | secret | yes, to deploy | Hostname or IP of the server |
| `DEPLOY_USER` | secret | yes, to deploy | SSH user that can run Docker |
| `DEPLOY_SSH_KEY` | secret | yes, to deploy | Private key for that user |
| `DEPLOY_PORT` | secret | no | SSH port, default 22 |
| `DEPLOY_PATH` | secret | no | App directory on the host, default `equipflow` |
| `DEPLOY_KNOWN_HOSTS` | secret | no | Pinned host key; without it the job trusts the host on first contact |
| `DEPLOY_URL` | variable | no | Public URL, shown on the deployment in the Actions tab |

`GITHUB_TOKEN` is used for GHCR and needs no setup. No secret or host is stored in the repository.

### The stack on the host

`deploy/docker-compose.prod.yml` runs four services:

| Service | Image | Notes |
|---|---|---|
| `caddy` | `caddy:2-alpine` | TLS and reverse proxy, config in `deploy/Caddyfile` |
| `api` | the published image, pinned by `IMAGE_TAG` | `/health/live` healthcheck, port 8080 internal |
| `db` | `pgvector/pgvector:pg18` | no published port; `pgdata` volume |
| `ollama` + `ollama-init` | `ollama/ollama` | embeddings only, pulls `mxbai-embed-large` once |

Chat runs on a hosted OpenAI-compatible endpoint (`LLM_PROVIDER`, `LLM_API_KEY`, `LLM_MODEL`,
`LLM_ENDPOINT`), so the host never runs a 7B model. Embeddings are always Ollama: `IEmbeddingPort`
is bound to `OllamaEmbeddingAdapter` in `Program.cs`, and the schema is `vector(1024)`.

### First deploy

```bash
# on the host, once
git clone https://github.com/Ahmed-Elhosiny/iti-equipflow-d5t3.git equipflow   # or let CD copy deploy/
cd equipflow && cp deploy/env.prod.example deploy/.env && chmod 600 deploy/.env
$EDITOR deploy/.env                       # database password, JWT key, CORS origin, domain, LLM key
GHCR_USER=<user> GHCR_TOKEN=<read:packages> ./deploy/bootstrap.sh --up
./deploy/migrate.sh                       # applies migrations, creates pgvector, seeds the corpus
```

Point the domain's A record at the host and open ports 80/443 before `bootstrap.sh --up`, so Caddy
can obtain its certificate.

### Roll back

The image tag is the commit SHA, and the compose file reads it from `deploy/.env`:

```bash
# on the host
IMAGE_TAG=<previous-sha> docker compose --env-file deploy/.env -f deploy/docker-compose.prod.yml up -d
```

Or run **Actions → CD → Run workflow** with that SHA in `image_tag` (the deploy job reuses the tag
that is already in GHCR; the build job still publishes the current commit).

### Verification checklist

```bash
curl -fsS https://$API_DOMAIN/health/live        # 200 once the process is up
curl -fsS https://$API_DOMAIN/health/ready       # includes the database and model probes
curl -fsS -X POST https://$API_DOMAIN/api/auth/login \
  -H 'content-type: application/json' \
  -d '{"username":"technician","password":"password"}'   # demo account, returns a token
```

Then, with the token: `POST /api/search` with `{"queryText":"What are the common causes of P-101 overheating?","topK":5}`
should answer with citations. The Swagger UI at `/swagger` is mapped **only** in the Development
environment (`Program.cs:337`), so a Production deployment serves the API without it; set
`ASPNETCORE_ENVIRONMENT=Development` in `deploy/.env` when reviewers need it.

### Notes and limits

- The stack assumes one host and one API instance, matching `docs/SYSTEM-DESIGN.md` (single-instance
  MVP). The semantic cache and the active-run registry are in memory.
- `deploy/migrate.sh` is the only migrate path in the repository: `--seed` runs the EF migrations,
  creates the `vector` extension and seeds baseline data, skipping any table that already has rows.
- Terraform for the host itself is not in this repository yet; the compose file, Caddy config and
  `bootstrap.sh` are the infrastructure as code today.

## 📄 License

MIT License — see [LICENSE](LICENSE) for details.
