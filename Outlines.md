# EquipFlow 
## Domain D5 (Industrial Field Maintenance) + Twist T3 (Cost Governor)

## Video Structure

| # | Section | Duration |
|---|---------|----------|
| 1 | The Problem 
| 2 | The Solution & Binding Principles 
| 3 | Architecture & Clean Design 
| 4 | Agents, Tools & The Agentic Layer 
| 5 | The T3 Twist: Cost Governor
| 6 | Models & Free-Tier Strategy 
| 7 | **Live Demo (5 Key Scenarios)**

---

## 1️⃣ The Problem (Business Context)

**Company:** EquipTech Manufacturing \
**Users:** Maintenance Technicians, Engineers, Managers, Supervisors

### The Pain
- Maintenance knowledge is **scattered** across:
  - Equipment manuals · SOPs · Troubleshooting guides · Safety procedures · Historical reports
- Technicians spend **hours** searching, cross-referencing, and drafting.
- The **real risk**: if an AI *hallucinates* a safety step in an industrial environment, the consequences are physical — injury, equipment damage, or worse.



> *"How do we give our field team a Copilot that answers fast, cites its sources, and never invents a safety procedure?"*

---

## 2️⃣ The Solution: EquipFlow

EquipFlow is an **AI-powered Equipment Maintenance Assistant** that:

| Capability | Description |
|-----------|-------------|
| **Ingests** | 30+ documents / 150+ pages (manuals, SOPs, guides) |
| **Retrieves** | Hybrid search (vector + keyword) with metadata filtering |
| **Grounds** | Every claim has a verifiable citation (page, section, document) |
| **Reasons** | Multi-agent workflow for genuine multi-step analysis |
| **Approves** | A human Supervisor must explicitly approve dispatch |
| **Governs** | Per-user token budgets with pre-flight estimation |

### The Three Binding Principles

| # | Principle | What It Means in EquipFlow |
|---|-----------|---------------------------|
| 1 | **Grounded, never guessing** | *"Not enough information"* is a **valid and required** answer |
| 2 | **The human holds the pen** | No dispatch without Supervisor approval |
| 3 | **Everything is observable** | Any run is inspectable by ID: which agent, which tool, which chunk, what it cost |

---

## 3️⃣ Architecture & Engineering

### Clean Architecture

```
┌─────────────────────────────────────────────────┐
│   ENTRY POINTS — ASP.NET Core APIs              │
├─────────────────────────────────────────────────┤
│   AGENTIC COORDINATION LAYER                    │
│   Orchestrator · Cost Governor · 3 Agents       │
├─────────────────────────────────────────────────┤
│   APPLICATION LAYER (CQRS + MediatR)            │
│   Commands · Queries · Handlers · Ports         │
├─────────────────────────────────────────────────┤
│   DOMAIN LAYER (Pure — no SDK, no framework)    │
│   WorkOrder · SafetyPrerequisite · UserBudget   │
│   ApprovalAction · Document · Equipment         │
├─────────────────────────────────────────────────┤
│   INFRASTRUCTURE LAYER                          │
│   EF Core · pgvector · LLM Adapters · Ollama    │
└─────────────────────────────────────────────────┘
```

**The acceptance test:** swapping the LLM provider, embedding model, or vector store requires **configuration + one adapter** — never changes to business logic.

### The Work Order State Machine (Domain-Enforced)

```
Draft ──submit──► PendingApproval ──approve──► Approved ──dispatch──► Dispatched
                       │                              │
                       └──reject──► Rejected ──resubmit──┘
```

**Key rule:** `Draft → PendingApproval` requires **all mandatory SafetyPrerequisites** to be completed. This is **structurally enforced in C#**, not left to the model.

---

## 4️⃣ The Agentic Layer (D5 Workflow)

### 3 Specialised Agents + Orchestrator

| Agent | Role | Allowed Tools |
|-------|------|---------------|
| **Symptom Matcher** | Match symptoms → probable faults | `SearchManuals`, `QueryFaultHistory` |
| **Diagnostic & Safety Planner** | Generate diagnostic steps + safety checklist | `GetEquipmentSpecs`, `GenerateSafetyChecklist` |
| **Work Order Generator** | Compose draft work order | `ValidateBudget`, `DraftWorkOrder` |
| **Orchestrator** | Coordinate + iteration breaker + timeout + graceful degradation | — |

### Key Engineering Guardrails
- **AG-003:** Per-agent tool allow-list — enforced in code, not just prompted.
- **AG-008:** Max-iteration breaker prevents runaway agent loops.
- **AG-009:** Per-step timeouts + exponential backoff retry.
- **AG-010:** Graceful degradation to plain RAG if agents fail.
- **AG-006:** Agents **never** decide authorization, approval, or budget.

---

## 5️⃣ The T3 Twist: Cost Governor

Every LLM call and tool invocation is budget-aware.

### Responsibilities

| Control | Implementation |
|---------|---------------|
| **CG-001** Per-user budget | Stored in DB, refreshed per session |
| **CG-002** Pre-flight estimation | `estimated_tokens × rate × 1.2 safety margin` |
| **CG-003** Budget-aware routing | Downgrade to cheaper model when budget tight |
| **CG-004** Hard cut-off | Stop execution when limit reached → `402 Payment Required` |
| **CG-005** Concurrency protection | Reservation-based budget locking |
| **CG-006** Actual usage accounting | Real tokens persisted per run |
| **CG-010** No bypass | Every model call passes through the Governor |

### Fallback Cascade

```
Under budget  →  Execute on preferred provider
Over budget   →  1. Cheaper model tier
                 2. Cached semantic match
                 3. Structured refusal (402)
```

---

## 6️⃣ Models

### LLM Generation Models

| Provider | Model | Free-Tier Access |
|----------|-------|------------------|
| **Google AI Studio** | `gemini-2.0-flash` / `gemini-2.5-flash` | Free tier at [aistudio.google.com](https://aistudio.google.com) |
| **NVIDIA NIM** | `nvidia/nemotron-*`, `deepseek-ai/*` | Free credits at [build.nvidia.com](https://build.nvidia.com) |
| **Ollama (local)** | `qwen2.5:7b-instruct` | 100% free, runs offline via `ollama pull` |

### Embedding Model

| Model | Dimensions | How to run |
|-------|-----------|-----------|
| `mxbai-embed-large` | 1024 | `ollama pull mxbai-embed-large` (local) |

### Why Provider Abstraction Matters
- One interface: `ILLMProvider` covers **completion + streaming + tool-calling + embeddings**
- ≥2 working implementations: **OpenAI-compatible** (Gemini/NVIDIA) + **Ollama** (local) + **Mock** (tests)
- Swap provider = change `appsettings.json` + one adapter. **Zero business logic changes.**
- This is also **why you never need to pay**: design for a free tier running out.

---

## 7️⃣ Live Demo — 6 Key Scenarios


###  Scenario 1 — Grounded Answer with Citations (FR-014, FR-015)

**Request:** `POST /api/chat`
```json
{ "message": "What are the torque specifications for P-101 mounting bolts?" }
```


---

###  Scenario 2 — Correct Refusal (FR-016, BR-003)

**Request:** `POST /api/chat`
```json
{ "message": "How do I bake a chocolate cake?" }
```

---

###  Scenario 3 — Multi-Agent Workflow (FR-021, AG-001)

**Request:** `POST /api/ai/analyze`
```json
{
  "symptomDescription": "P-101 is overheating and making a grinding noise",
  "equipmentIdHint": "P-101"
}
```

---

###  Scenario 4 — The Safety Gate + Supervisor Approval (FR-019, FR-026, FR-027)



| Step | Action | Result |
|------|--------|--------|
| 1 | `POST /api/workorders` (create draft) | `201` |
| 2 | `POST /submit` **without** safety prerequisite | ❌ `409` — *"must have at least one safety prerequisite"* |
| 3 | Add + complete safety prerequisite (LOTO) | `204` |
| 4 | `POST /submit` | `204` → `PendingApproval` |
| 5 | `POST /approve` **as Technician** | ❌ `403` (RBAC blocks it) |
| 6 | `POST /approve` **as Supervisor** | `204` → `Approved` |
| 7 | `POST /dispatch` | `204` → `Dispatched` |

---


### Scenario 5 — Observability & Trace (OBS-001, OBS-002)

**Request:** `GET /api/runs/{runId}`

832504ef-c091-4afa-b126-0c728e7dccac



