# EquipFlow AI Usage Log

## 1. Purpose and Honesty Statement
This document is an honest engineering log detailing how AI tools were utilized during the development of EquipFlow. AI was used as a governed participant in the development process, not as an autonomous author. The goal of this log is to demonstrate deliberate direction of AI tools, rigorous verification of their output, and the correction of their mistakes. A log claiming flawless AI usage would be dishonest; this document highlights where AI failed and how human judgment corrected it.

## 2. Human Accountability Statement
The human candidate (Ahmed Elhosiny) is solely responsible for the final submitted code, architecture decisions, security controls, and documentation. Every line of code, architectural boundary, and security gate was reviewed, understood, and approved by the human developer. AI tools do not hold accountability for this submission.

## 3. AI Delegation Categories

| Category | What was Delegated to AI | What was Written/Enforced by Human |
|---|---|---|
| **Architecture & Design** | Brainstorming Clean Architecture boundaries, CQRS patterns, and drafting ADR structures. | Defining the core Domain model (WorkOrder state machine, safety prerequisites, approval gates) and enforcing strict layer dependencies. |
| **Implementation** | Generating boilerplate code, MediatR handlers, EF Core configurations, and adapter scaffolding (pgvector, OpenAI). | Reviewing all generated code for Clean Architecture violations, ensuring Domain purity, and defining business rules. |
| **Testing** | Generating xUnit test structures, mock setups, and test data generation. | Defining the actual test scenarios, especially adversarial cases, safety gate enforcement, and the negative test matrix. |
| **Debugging** | Assisting in diagnosing EF Core concurrency issues, SSE streaming parsing errors, and DI scope lifetimes. | Identifying the root cause of security flaws (e.g., fail-open authentication) and directing the fix. |
| **Documentation** | Structuring the BRD, SDD, and Evaluation reports based on human-provided bullet points and requirements. | Verifying that documentation matches actual implementation and explicitly documenting deferred work/gaps. |
| **Repo Hygiene** | Generating GitHub Action workflows, PR templates, and conventional commit hooks. | Enforcing the PR workflow, self-review mandates, and branch protection rules. |

## 4. Verification Process

AI-generated code is inherently untrustworthy until proven otherwise. The following verification gates were applied to all AI output:

1. **Build Verification:** Every AI-generated code block was subjected to `dotnet build` to ensure no hallucinated dependencies, missing namespaces, or syntax errors.
2. **Unit/Integration Tests:** AI-generated tests were run via `dotnet test`. Tests that passed trivially or tested implementation details rather than behavior were rewritten by the human to ensure they actually tested domain rules (e.g., structural safety gates).
3. **Manual API/CLI Verification:** The "5-Minute Demo Path" was manually executed end-to-end. This caught critical integration gaps that AI unit tests missed (e.g., CLI token mismatch, CLI silently swallowing SSE refusal events).
4. **Issue/PR Workflow:** All work was tracked via GitHub Issues and PRs. AI was used to draft PR descriptions, but the human verified the "What/Why/How tested" sections against actual manual test results.
5. **Mandatory Self-Review:** Every PR required 3 inline self-review comments (Architectural, Technical, Security) to force human reflection on AI-generated code before merging.

## 5. Concrete Examples of AI Mistakes and Corrections

This section details specific instances where AI generated flawed, insecure, or incorrect code, and how human judgment caught and corrected it.

### Mistake 1: Hardcoded Blended Pricing in Cost Governor (T3 Twist)
- **What AI did:** AI initially generated a Cost Governor implementation that used a hardcoded blended rate of `.01` per 1K tokens for pre-flight estimation to "make the math simple".
- **Why it was wrong:** This violated the T3 requirement for config-driven, provider-specific pricing and made the system unable to route to cheaper models accurately.
- **The Correction:** The human caught this during PR review and forced a refactor to resolve pricing dynamically from `IOptions<OpenAIOptions>` (Issue #244).

### Mistake 2: Fail-Open Security in Agentic Orchestrator
- **What AI did:** AI generated an agentic orchestrator that silently fell back to a hardcoded `MockUserId` when the JWT token was missing or invalid, attempting to "make local testing easier without breaking the flow".
- **Why it was wrong:** This was a massive security flaw (Fail-Open). It allowed unauthenticated users to execute agentic workflows and bypass object-level authorization.
- **The Correction:** The human identified this as a critical SEC-001 violation and refactored the orchestrator to fail closed, throwing an `InvalidOperationException` on anonymous identity (Issue #238).

### Mistake 3: CLI Token Field Mismatch
- **What AI did:** AI generated the CLI login command expecting an `accessToken` field from the API JSON response, while the API actually returned a `token` field. 
- **Why it was wrong:** The AI didn't catch this because it was generating code in isolation without running the integrated system. It caused the CLI demo path to fail immediately.
- **The Correction:** Manual CLI testing revealed the login failure. The human directed the AI to fix the JSON parsing to match the actual API contract and add graceful error handling (Issue #248).

### Mistake 4: Silent CLI Failures on Budget Enforcement
- **What AI did:** When the backend correctly refused an LLM call due to ADR-004 budget enforcement, the AI-generated CLI SSE parser simply ignored the `refusal` event and printed a blank screen.
- **Why it was wrong:** It hid the fact that the backend was working correctly and strictly enforcing cost controls, making the system appear broken to an evaluator.
- **The Correction:** Manual testing exposed the silent failure. The human directed the AI to parse the `refusal` event and display the backend's structured error message (Issue #250).

## 6. The December Sprint: What the Measurements Caught

The four examples above are from the build phase. The entries below cover 14 to 19 December 2026, when
the retrieval path was rebuilt and the evaluation harness started producing real numbers. Each entry
names the pull request and the artifact that shows it, so a reader can check the claim rather than
take it. Where the repository does not record who noticed something, the entry says what caught it
instead of naming a person.

### Mistake 5: The Title Page Won the Match (PR #364)

- **What AI produced:** a seeding path that stored each document's front matter as a chunk. The front
  matter repeats the document's own name.
- **Why it was wrong:** for "How do I replace the mechanical seal on P-101?" the title page was the
  best-matching chunk in the whole corpus, so the model was handed the synthetic-sample disclaimer
  instead of the procedure. Every seeded document had this trap and nothing in the tests looked at
  which chunk was retrieved.
- **The Correction:** `SeedChunkPlan` no longer stores the title page, and page numbers are computed
  before it is dropped so existing citations still count from page 1. No test in the suite looked at
  which chunk a question retrieved, so nothing failed while this was wrong.

### Mistake 6: A Section Was Not a Chunk (PR #365)

- **What AI produced:** chunking at the chunker's default of 500 characters.
- **Why it was wrong:** the six-step lockout sequence came back as three fragments, and a PPE
  paragraph competed with the steps for one of three answer slots. The retrieval unit was smaller than
  the unit a technician acts on, and the seeded documents were small enough that the default looked
  harmless.
- **The Correction:** a 2,100-character section budget, which makes one markdown section one chunk for
  this corpus: 263 sections, the longest just over 2,000 characters. The answer unit and the
  retrieval unit are now the same thing.

### Mistake 7: Ranking a Named Document Put the Procedure Last (PR #367)

- **What AI produced:** ranking every section of a named document by how many of the question's words
  it contains.
- **Why it was wrong:** every section of the seal procedure contains the word "seal", so removal and
  installation ranked seventh and eighth of twelve. The answer cited the right document and the wrong
  sections.
- **The Correction:** a named document is now read in written order, up to `TopK - 2` sections and a
  10,000 character ceiling, with no relevance score because nothing measured relevance.

### Mistake 8: A Confident Answer for a Machine the Plant Does Not Document (PR #346)

- **What AI produced:** an answer of 190 Nm for "K-501 compressor casing bolt torque", taken from the
  P-101 casing bolt table, with a hedge note admitting the passages did not label K-501.
- **Why it was wrong:** this is the failure the D5 brief warns about. There is no K-501 in the corpus,
  and the number is a different machine's torque presented as a finding.
- **The Correction:** an absent-equipment gate refuses a question naming a tag no document mentions,
  before retrieval and without consulting a score. The same case, GM-036, refuses in the 19 December
  run. Caught by the harness, not by the interface: the answer looked helpful.

### Mistake 9: A Correct Refusal the API Did Not Label (PR #339)

- **What AI produced:** a refusal parser that compared the answer's sources line to `none`.
- **Why it was wrong:** the model wrote "Sources: none." with a full stop, so a correct refusal was
  recorded as a normal answer. Any consumer trusting the refusal flag, including a UI badge, would
  have been wrong.
- **The Correction:** trailing punctuation is stripped before the comparison.

### Mistake 10: A Prompt Revision That Cost More Than It Fixed (PR #368, Reverted in PR #369)

- **What AI produced:** answer prompt v3, aimed at answers that were being cut at the token limit
  before they reached their `Sources:` line.
- **Why it was wrong:** measured on the same 37 answer cases it cost 16 citations and 14 grounded
  answers, 21 and 19 against 37 and 33. The comparison is in `eval/results/2026-12-19-prompt-v3.json`
  beside `eval/results/2026-12-19.json`.
- **The Correction:** reverted in full, and the truncation fixed at its cause instead:
  `MaxAnswerTokens` is 1,200, an answer that ends because the budget ran out is detected and retried
  once at double the budget, and the first attempt's tokens are still charged. A cut answer looks like
  an answer minus its sources line, so detection is what stops it being served.

### Mistake 11: A Deadline That Covered Half the Calls (PR #368)

- **What AI produced:** a per-attempt deadline around the completion call.
- **Why it was wrong:** it wraps `CompleteAsync` only. `StreamAsync` has no deadline and can hang. No
  product path calls it today, so the defect is latent rather than live, but the deadline work could
  easily have been described as covering every model call.
- **The Correction:** none yet. It is recorded in `docs/EVALUATION.md` section 10 and in the gap table,
  which is the honest state: one call path is bounded and the other is not.

### Mistake 12: The Report Got Its Own Numbers Wrong (PR #370)

- **What AI produced:** the first draft of the evaluation report's prompt-v3 section, and an earlier
  draft's latency table.
- **Why it was wrong:** the cost was stated against the wrong baseline, which made it read larger than
  it is, and the latency cells in the earlier draft came from a different run than the one the
  document reports. Both were numbers about the evaluation, written from memory of a previous run
  rather than read out of the file.
- **The Correction:** two follow-up commits before the merge, `e8f321e` for the latency cells and
  `a6c7601` for the cost. The section now states the cost against the same 37 answer cases (citations
  37 to 21, grounded 33 to 19) and tells the reader to take the counts from
  `eval/results/2026-12-19-prompt-v3.json` rather than from the paragraph. This one is included
  because a report about AI output that leaves out the AI getting its own numbers wrong is not an
  honest report.

### What Made These Visible (PRs #341, #342, #363)

None of the entries above were caught by the test suite as it stood. They were caught by a harness
that calls the live API and scores retrieval, citations, groundedness and refusals against a golden
set. The earlier version of that check replaced the retrievers with stubs and asserted a 100 percent
hit rate, which cannot fail for a retrieval reason; `eval/README.md` says so in its first paragraph.
The harness started at 42 cases, and the four questions behind the Ask page suggestion buttons joined
it in PR #363, which is how it reached 46. Every number quoted in `docs/EVALUATION.md` traces to a
result file in `eval/results/`.

## 7. Known Limitations and Deferred Work

- **Orchestrator Budget Reservation Gap:** The orchestrator currently struggles to pass a valid `ReservationId` to the LLM provider in some CLI execution paths, triggering ADR-004 violations. This is documented as a known gap in the SDD and represents a deliberate fail-closed behavior rather than a silent bypass.
- **OpenTelemetry Integration:** Deferred in favor of a custom Agent Event Store to meet the MVP deadline. Basic event logging is sufficient for the MVP evaluation harness.
- **Cross-Encoder Re-Ranking:** Deferred due to latency and cost constraints for the MVP corpus size.

## 8. Final Submission Responsibility Statement

I, Ahmed Elhosiny, confirm that I have read, understood, and verified every component of this submission. AI tools were used to accelerate boilerplate, explore design spaces, and draft documentation, but all architectural boundaries, security controls, and domain rules were strictly enforced by human judgment. I take full responsibility for the quality, security, and correctness of the EquipFlow D5T3 submission.
