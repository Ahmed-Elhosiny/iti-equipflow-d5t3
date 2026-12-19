# EquipFlow — Industrial Maintenance Copilot (D5T3)

> **ITI Technical Instructor Assessment**
> **Assigned Variant:** D5T3 (Domain: Industrial Field Maintenance | Twist: Cost Governor)
> **Variant Derivation:** Domain D5 = (National ID last two digits) mod 7 | Twist T3 = (Sum of all National ID digits) mod 8. *(Replace with your actual derivation if required by your specific invitation).*

An AI-powered equipment maintenance assistant for EquipTech Manufacturing. It ingests technical documentation, answers questions with verifiable citations, and executes a multi-step diagnostic workflow through a team of specialised AI agents — while a human Supervisor approves anything consequential and a Cost Governor enforces per-user token budgets.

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

Providers are registered as **.NET Keyed Services** and resolved dynamically via `ILLMProviderFactory`. The chain a request is tried against is exactly what configuration names: `Llm:DefaultProvider`, then `Llm:FallbackProvider` if one is set. Budget-aware routing on top of that chain (pre-flight estimation, cheaper tiers) is **not implemented**; nothing requests a specific model yet, so the router's answer is only used to price a reservation. Where the router returns no cheaper route, `CostGovernorService` substitutes a synthetic route at half the primary price (`MockFallbackRateMultiplier`). In the shipped API that route cannot win: `BudgetAwareModelRouter` returns a route for any non-zero primary price, and a primary of zero makes the synthetic price zero too, which fails the cheaper-than-primary test. It is reachable only by a host that supplies no router, which is how the cost governor's unit tests build the service, and one of them asserts a refusal whose estimated cost is the invented figure. `docs/SYSTEM-DESIGN.md` section 5.1 states the exact lines and the conditions.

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

The mock returns fixed, canned completions. It is for checking that the wiring works end to end, not for judging answer quality. Embeddings are always served by Ollama, whatever the chat provider is, so Ollama must be running with `mxbai-embed-large` pulled even on this path.

The Docker stack in `docker-compose.yml` needs neither choice: it runs chat on the containerised Ollama and pulls `qwen2.5:7b-instruct` and `mxbai-embed-large` on first start, so it needs no key. The Docker containers do not read `.env`; their settings live in `docker-compose.yml`.

---

## 📋 Current Implementation Status

| Capability | Status | Notes |
|---|---|---|
| Clean Architecture + CQRS | ✅ Implemented | Strict layer separation, MediatR |
| Work Order Lifecycle | ✅ Implemented | Draft → PendingApproval → Approved/Rejected → Dispatched |
| Safety Prerequisites | ✅ Implemented | Structural enforcement — unresolved prerequisites block dispatch |
| Approval Gate | ✅ Implemented | Supervisor approve/reject/edit-and-approve, fully audited |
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
- (Optional) Ollama running locally if you want to use the free local chat model instead of OpenAI. Embeddings always use Ollama, and the Docker stack starts its own.

### 1. Environment Setup
Nothing to configure for the Docker stack: it runs chat on the containerised Ollama and pulls the models it needs. To use a hosted model instead, set `Llm__OpenAI__ApiKey` and `Llm__DefaultProvider: OpenAI` in the `api` service's environment in `docker-compose.yml`. The stack does not read `.env`; `.env.example` documents the variables for running the API outside Docker.

Running the API directly (`dotnet run --project src/WebApi`) is the case where you must choose a provider first: see [Choosing an LLM provider](#choosing-an-llm-provider).

### 2. Start the Stack & Seed Data
This command starts the database, applies EF Core migrations, populates 12 equipment instances, 4 user budgets, and the document corpus.
```bash
docker compose up -d
docker compose --profile tools run --rm seed
```

### 3. Access the API
The API is now running at `http://localhost:5000`.
- **Swagger UI:** `http://localhost:5000/swagger`
- **Health Check:** `http://localhost:5000/health`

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

Follow this numbered script to experience every core capability of the D5T3 variant:

1. **Authenticate:** Use the `/api/auth/login` endpoint in Swagger to get a JWT token for a `Technician` (password: `password`).
2. **Ingest a Document:** As a `Manager`, POST a PDF to `/api/documents` with `equipmentId` and `productionLine` set (for example `P-101` and `Line-1`). The document is chunked the same way the seeded corpus is: one numbered section per chunk (`1. Scope`, `2. Tools and Equipment`, ...), each chunk carrying the page it starts on and the equipment it belongs to. Ask a question the document answers and the citation names its section and page. Posting the same file again returns the same document id instead of a duplicate. A PDF with no numbered headings is stored as one section, and a DOCX cites no page because the format carries none.
3. **Ask a Grounded Question:** Send a POST request to `/api/chat` with: *"What are the common causes of P-101 overheating?"* Observe the verifiable citations in the response.
4. **Run the Multi-Agent Workflow:** POST to `/api/ai/analyze` with the symptom: *"Pump P-101 is drawing 18% more current than normal and discharge pressure is low."* Observe the 3-agent sequential execution (Symptom → Diagnostic → Work Order).
5. **Act on the Approval Gate:** Take the `WorkOrderId` from the previous step and POST to `/api/workorders/{id}/submit`. Then, log in as a `Supervisor` and POST to `/api/workorders/{id}/approve`.
6. **Test Safety Guardrails (Adversarial):** Try to dispatch the work order *without* completing the mandatory safety prerequisites, or send a prompt injection attempt. Observe the system structurally refuse the request.
7. **Inspect the Trace:** Use the `X-Correlation-Id` from the response headers to query `/api/runs/{runId}` and inspect the step-by-step agent execution, tool invocations, and genuine token costs.
8. **Check the Cost Governor:** Query `/api/cost/spend` to see how the T3 Cost Governor tracked the token usage and enforced the budget.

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
| Telemetry | Custom Event/Trace Store (PostgreSQL + JSONB) | � |
| Testing | xUnit + NSubstitute + Testcontainers | latest |

---

## 📄 License

MIT License — see [LICENSE](LICENSE) for details.
