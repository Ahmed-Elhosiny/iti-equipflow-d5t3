# EquipFlow Agentic Workflow Documentation

## 1. Executive Summary

EquipFlow implements a **Sequential Supervisor Orchestration Pattern** (ADR-001) to execute the D5 (Industrial Field Maintenance) multi-step diagnostic workflow. The system uses three specialized AI agents coordinated by a central orchestrator, with strict boundaries enforced by the Application and Domain layers.

**Core Principle:** The LLM is never the authoritative source of maintenance facts or safety decisions. It acts as a synthesizer over retrieved evidence, while the backend deterministically enforces safety prerequisites, approval gates, and cost controls.

---

## 2. Orchestration Pattern: Sequential Supervisor

### 2.1 Why Sequential Supervisor? (ADR-001)

The D5 Industrial Field Maintenance workflow is inherently sequential:
1. **Symptom Matching** → Identify equipment and probable faults
2. **Diagnostic & Safety Planning** → Generate diagnostic steps and safety prerequisites
3. **Work Order Generation** → Compose a draft work order

**Alternatives Considered:**
- **Dynamic Planner-Executor:** Rejected because D5 workflow is predictable and fixed. Dynamic planning adds latency and cost without business value.
- **Parallel Agents:** Rejected because each step depends on the previous step's output (typed contracts).
- **Single Monolithic Agent:** Rejected because it violates the Single Responsibility Principle and makes tool allow-listing impossible.

**Trade-off:** Higher latency vs parallel execution, mitigated by parallel tool calls within each agent step and aggressive caching of equipment specs.

---

## 3. Agent Specifications

### 3.1 SymptomMatcherAgent

**Role:** Match user-reported symptoms to equipment and historical fault patterns.

**Input Contract:**
```csharp
record SymptomMatchInput(string SymptomDescription, Guid? EquipmentIdHint);
```

**Output Contract:**
```csharp
record SymptomMatchOutput(
    Guid EquipmentId,
    string ManualRevision,
    IReadOnlyList<MatchedSymptom> MatchedSymptoms,
    IReadOnlyList<Citation> EvidenceChunks);
```

**Allowed Tools:**
- `SearchManuals` (RAG retrieval)
- `QueryFaultHistory` (read fault database)

**Termination Condition:**
- Returns ranked faults with citations, OR
- `IsGrounded = false` if insufficient evidence (triggers graceful degradation to plain RAG).

**Failure Behavior:**
- Retrieval outage → Degraded mode (plain RAG answer with "retrieval degraded" warning).

---

### 3.2 DiagnosticSafetyPlannerAgent

**Role:** Generate evidence-based diagnostic sequences and explicit safety prerequisites.

**Input Contract:**
```csharp
record DiagnosticPlanInput(
    Guid EquipmentId,
    string ManualRevision,
    IReadOnlyList<MatchedSymptom> MatchedSymptoms);
```

**Output Contract:**
```csharp
record DiagnosticPlanOutput(
    string DiagnosticStepsMarkdown,
    IReadOnlyList<SafetyPrerequisite> SafetyPrerequisites,
    IReadOnlyList<Citation> Citations);
```

**Allowed Tools:**
- `GetEquipmentSpecs` (read equipment data)
- `GenerateSafetyChecklist` (RAG retrieval for safety procedures)

**Termination Condition:**
- Plan emitted where every factual claim has a citation OR is marked "unsupported".

**Failure Behavior:**
- Schema-validation failure → one retry → Degraded mode.

---

### 3.3 WorkOrderGeneratorAgent

**Role:** Compose a draft work order from validated diagnostic findings.

**Input Contract:**
```csharp
record WorkOrderInput(
    Guid EquipmentId,
    DiagnosticPlanOutput DiagnosticPlan);
```

**Output Contract:**
```csharp
record WorkOrderOutput(
    string Title,
    string Description,
    IReadOnlyList<SafetyPrerequisite> SafetyPrerequisites,
    decimal EstimatedCost);
```

**Allowed Tools:**
- `ValidateBudget` (Cost Governor query)
- `DraftWorkOrder` (compose only, no persistence)

**Termination Condition:**
- Draft DTO returned, OR
- Budget refusal via cascade (HTTP 402 structured refusal).

**Failure Behavior:**
- Budget exhausted → `BudgetExhausted` structured refusal.

---

## 4. Orchestrator Lifecycle

The `SequentialSupervisorOrchestrator` manages the end-to-end workflow:

```
Initialized → PreFlight → SymptomMatching → Planning → Drafting → Completed
                                              ↓
                            Degraded | Refused | BudgetExhausted | Failed | Cancelled
```

### 4.1 Responsibilities

1. **Mint Correlation ID** and emit `AgentRunStarted` event.
2. **Retrieve before the first model call**, through the same search query the Ask endpoint runs, and
   refuse the run if the retrieval gates refuse the question. The verdict does not depend on the model
   deciding to call a search tool (PR #347).
3. **Per-step Cost Governor pre-flight** → invoke agent → schema-validate → bounded retry (max 1 retry).
4. **Enforce `MaxIterations`** inside each agent's tool loop (breaker = 3 iterations).
5. **Deadlines**: a per-attempt deadline of `Agentic:StepTimeoutSeconds`, 120 s in `appsettings.json`
   and 300 s in `appsettings.Development.json`, and a global `Agentic:GlobalTimeoutSeconds` of 300 s
   and 600 s respectively. The per-attempt deadline wraps the completion call; it does not cover a
   streaming call, which nothing in the product makes today.
6. **Graceful degradation** to plain RAG with citations on unrecoverable failure.
7. **Close run**: emit `AgentRunCompleted`, reconcile tokens/cost.

### 4.2 Typed Contracts (Not Free-Form Text)

Agents communicate through **C# records** (strongly typed), not free-form text. This ensures:
- Schema validation at compile time
- No prompt injection via inter-agent messages
- Deterministic handoff logic

### 4.3 Evidence Passages, Not Remembered Identifiers

The passages retrieved before the run are passed into the planner as
`DiagnosticPlanInput.Evidence` (a list of `EvidenceChunk`). Each diagnostic step names the passage it
came from, `DiagnosticStep(Description, EvidenceChunkId)`, and the identifier is resolved server-side
against that evidence, so the step the UI renders carries its manual, section and page (PRs #350 and
#351). The point is that the model never has to recall an identifier it was never shown.

Safety prerequisites are the exception: `SafetyPrerequisite(Description, IsMandatory)` has no evidence
field, so a safety step renders without a passage while the diagnostic steps beside it have one. That
is recorded as a gap in `docs/SYSTEM-DESIGN.md` section 8, not solved here.

### 4.4 Retrieval Gates Run Before the Agent Layer

Two gates can end a run before any model call, and they do not consult a relevance score:

- **Absent-equipment gate.** A question naming a machine tag that no document mentions is refused from
  the question and the corpus alone. This is what stops "K-501 compressor casing bolt torque" from
  being answered with the nearest pump's torque table (PR #346).
- **Out-of-corpus vocabulary gate.** A question that shares no content word with the corpus, or that
  carries a corpus-unknown word while sharing too few words to carry a subject, is refused before the
  embedding call (PRs #360 and #361).

A third rule is not a gate but changes what the model sees: a question that names a document, by code
or by covering at least 80 percent of a title's content words, makes that document lead, and its
sections are read in written order rather than ranked (PRs #362, #366 and #367).

Both gates refuse before scoring because the score cannot distinguish an unrelated question from a
well matched one: a passage found by only one retriever caps at 0.5 under fusion, so the floor decides
which of the two behaviours is in force. At the Development value of 0.40 a single-retriever passage
can clear it; at the production value of 0.60 it cannot. The measured run in `docs/EVALUATION.md` used
0.40.

---

## 5. Tool System Architecture

### 5.1 Static Tool Registry

The `StaticAgentToolRegistry` defines which tools each agent can invoke. This prevents **Excessive Agency** (OWASP LLM Top 10).

**Tool Categories:**
- **Read-only tools:** `SearchManuals`, `QueryFaultHistory`, `GetEquipmentSpecs`, `GenerateSafetyChecklist`, `ValidateBudget`
- **Write tools (gated):** `CreateWorkOrderExecutor` (requires Supervisor approval)
- **Control tools:** `EmitAgentEvent` (observability)

### 5.2 Tool Dispatch Chain

Every tool invocation passes through three dispatchers:

```
Agent Request
    ↓
[1] ValidatingToolDispatcher
    - Schema validation (JSON Schema)
    - Type checking
    ↓
[2] AuthorizingToolDispatcher
    - Role-based access control (RBAC)
    - Agent allow-list check
    - Object-level authorization
    ↓
[3] ToolDispatcher (Core)
    - Execute tool
    - Record invocation in AgentEventStore
    - Return structured result
```

### 5.3 Gated Write Tool

The most consequential action (`DispatchWorkOrder`) is **never** executed by the LLM directly. It requires:
1. Work Order in `Approved` state
2. All mandatory `SafetyPrerequisites` resolved
3. Explicit `Supervisor` role approval
4. Audit trail in `ApprovalActions` table

This satisfies **FR-019** (Approval-Gated Write Capability) and **BR-005** (Safety Before Dispatch).

---

## 6. Cost Governor Integration (T3 Twist)

Every agent step is budget-aware:

### 6.1 Pre-Flight Estimation

```csharp
var estimate = estimatedTokens × providerRate × safetyMargin(1.2);
var reservation = await costGovernor.EstimateAndReserveAsync(userId, estimate);
```

### 6.2 Budget-Aware Routing Cascade

If the primary model (e.g., OpenAI gpt-4o) exceeds the user's remaining budget:
1. **Fallback 1:** Cheaper model (e.g., Ollama llama3.2)
2. **Fallback 2:** Semantic cache hit
3. **Fallback 3:** Structured refusal (HTTP 402)

### 6.3 Post-Execution Reconciliation

After the agent completes, actual token usage is reconciled:
```csharp
await costGovernor.CommitAsync(userId, reservationId, actualCost);
```

This prevents race conditions and silent overspending (CG-005).

### 6.4 What a run costs, and what the budget means

The ledger prices a run from the provider's own token counts:

```
actualCost = promptTokens/1000 x Llm:OpenAI:PromptTokenPricePer1K
           + completionTokens/1000 x Llm:OpenAI:CompletionTokenPricePer1K
```

The rate is looked up by the model id the provider reports, falling back to the published
gpt-4o-mini prices ($0.15 and $0.60 per million). Neither `qwen2.5:7b-instruct` nor the development
proxy's `auto` is in the pricing table, so **every run is priced as gpt-4o-mini whatever actually
answered**: a local answer carries a cost it does not have, and a dearer hosted model would be
undercounted. The token counts are real; only the rate is a stand-in.

A measured ask costs about $0.00024, so the seeded allowance of $5 per user per month
(`CostGovernor:DefaultMonthlyBudgetUsd`) is roughly 20,000 asks. The allowance is a dollar figure and
is seeded as one; it used to be derived from a token budget at a flat $1.00 per 1,000 tokens, about
6,700 times the rate the ledger charges, which produced a $100 allowance nobody could spend. To
demonstrate the refusal deliberately, a Manager or Supervisor sets a user's limit with
`PUT /api/budgets/{userId}` rather than waiting for a month of asks.

---

## 7. Observability & Tracing

Every agent run is fully inspectable by `RunId`:

### 7.1 Agent Events

The `AgentEventStore` persists:
- `AgentRunStarted` / `AgentRunCompleted`
- `ToolInvoked` (name, parameters, result summary)
- `LLMCallCompleted` (model, tokens, cost, latency)
- `BudgetReserved` / `BudgetCommitted`

### 7.2 Correlation ID Flow

```
HTTP Request (X-Correlation-Id)
    ↓
Orchestrator (RunId = CorrelationId)
    ↓
Agent Step (AgentEvent with RunId)
    ↓
Tool Invocation (AgentEvent with RunId)
    ↓
LLM Call (AgentEvent with RunId)
    ↓
Budget Deduction (UsageRecord with RunId)
```

This satisfies **OBS-001** (Correlation ID) and **OBS-002** (LLM Tracing).

---

## 8. Graceful Degradation

The system degrades gracefully on failure:

| Failure Mode | Degradation Behavior |
|--------------|---------------------|
| **LLM Provider Unavailable** | Retried on the same provider for transient failures, then tried on the one configured fallback if there is one. No third tier exists. |
| **Retrieval Outage** | Plain RAG with "retrieval degraded" warning |
| **Schema Validation Failure** | One retry → structured refusal |
| **Budget Exhausted** | HTTP 402 with actionable options |
| **Timeout** | Cancel run, emit `AgentRunFailed`, return partial results if available |

What the provider row means, because it used to say something else. The chain is a primary plus at
most one fallback, resolved at startup from `Llm:DefaultProvider` and `Llm:FallbackProvider`. A
provider named in configuration that cannot run stops startup with a message naming the setting,
rather than being skipped. A transient failure is retried on the same provider with bounded backoff,
and only then is the fallback tried. A mock in the fallback position cannot serve an answer: the ask
endpoint refuses a mock completion with 503 rather than presenting canned text as a grounded one. The
OpenAI → Ollama → Mock cascade this table used to describe was never built.

---

## 9. Safety Gates (Structural, Not Prompts)

Unlike systems that rely on "prompting the model to be safe", EquipFlow enforces safety structurally:

1. **Safety Prerequisite Gate:** `WorkOrder.SubmitForApproval()` throws if mandatory prerequisites are unresolved.
2. **Supervisor Approval Gate:** Only `Supervisor` role can approve via `ReviewWorkOrderCommand`.
3. **Dispatch Gate:** `WorkOrder.Dispatch()` requires `Approved` status + all safety checks cleared.

These rules are enforced by the **Domain Aggregate** (`WorkOrder.cs`) and verified by **Domain Unit Tests** (`DispatchTests`, `SubmissionApprovalGateTests`).

---

## 10. How to Inspect a Run

Every run can be inspected by `RunId`:

```bash
# Get run trace
curl -H "Authorization: Bearer <token>" http://localhost:5000/api/runs/{runId}

# Response includes:
{
  "runId": "abc-123",
  "status": "Completed",
  "steps": [
    {
      "agentName": "SymptomMatcherAgent",
      "toolsInvoked": ["SearchManuals", "QueryFaultHistory"],
      "tokensUsed": 1200,
      "costUsd": 0.0024,
      "latencyMs": 1450
    },
    ...
  ],
  "totalCostUsd": 0.0089,
  "citations": [...]
}
```

This satisfies **NFR-002** (Traceability) and **FR-005** (Orchestration inspectability).

---

## 11. Conclusion

EquipFlow's agentic workflow demonstrates that AI-powered industrial tools can be built securely by:
- **Treating the LLM as a synthesizer**, not an authoritative agent
- **Enforcing safety structurally** in the Domain layer
- **Gating write operations** behind deterministic approval gates
- **Governing cost** with pre-flight estimation and hard cut-offs
- **Providing full observability** via Correlation IDs and Agent Events

This architecture satisfies the ITI Brief's requirement for a bounded, auditable, and cost-controlled multi-agent system.
