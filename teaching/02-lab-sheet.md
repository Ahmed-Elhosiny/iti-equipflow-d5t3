# Lab sheet: four questions, and one harness run

Sixty minutes. Five exercises, four of them compulsory. You need the stack from this repository
running on your own machine, seeded, with the API reachable at `http://localhost:5000`.

The sheet is written as a worksheet, so it can be handed out as it is. Each exercise gives you the
call, what you should see, and what it proves. "What you should see" is the answer key: if your
output disagrees, the disagreement is the finding, and it is worth writing down.

## Before you start (10 minutes, once)

```bash
docker compose up -d                              # db, ollama, models, api
docker compose --profile tools run --rm seed      # migrates, then embeds the 30 seed documents
curl -s http://localhost:5000/health/live         # {"status":"Healthy"}
```

The first `up` pulls two models, about 4.7 GB for the chat model alone. The seed step embeds the
whole corpus and takes a few minutes on CPU. Neither has to be repeated for a second lab session
unless you drop the database volume with `docker compose down -v`.

The seeded users are `technician`, `engineer`, `manager` and `supervisor`. All four use the password
`password`. The question and search endpoints accept the first three. `supervisor` exists for
approval and dispatch.

Get a token and keep it in the shell for the rest of the lab:

```bash
TOKEN=$(curl -s -X POST http://localhost:5000/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"technician","password":"password"}' | jq -r .token)
```

Two things to know before you loop anything. `/api/chat/ask` and `/api/ai/analyze` allow 10 requests
per minute per window, with a queue of 2, and answer 429 past that. The token expires after 60
minutes, so re-run the login when a call starts returning 401.

## Exercise 1: a question that should be answered with citations (10 min)

```bash
curl -s -X POST http://localhost:5000/api/chat/ask \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"question":"What are the common causes of P-101 overheating?"}' \
  | jq '{answer, citations, isRefusal, refusalReason}'
```

**What you should see:** a numbered list of four causes (over-greasing, loss of seal flush,
misalignment, a failing bearing) and at least one citation to the P-101 Centrifugal Pump
Troubleshooting Guide, section `2. Bearing Housing Overheating`. On the 19 December run that was the
only citation, and the case was scored grounded.

**What it proves:** the answer is written over retrieved passages, and the citation names the section
those passages came from. The prose is the model's. The attribution is the system's, built by mapping
the passage numbers in the model's `Sources:` line onto the passages that were actually retrieved, so
a citation cannot name a document the model never saw.

**Check before you move on:** open `src/WebApi/Endpoints/ChatEndpoints.cs` and find `ParseAnswer`.
The citations are built from the last non-empty line of the answer and nothing else. If a model stops
before writing `Sources:`, the prose is served and the citations come back empty, which is why the
citation count is a product behaviour and not a decoration.

## Exercise 2: a question that should be refused (10 min)

Two refusals, arrived at two different ways.

```bash
curl -s -X POST http://localhost:5000/api/chat/ask \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"question":"K-501 compressor casing bolt torque M16?"}' \
  | jq '{answer, citations, isRefusal, refusalReason}'
```

**What you should see:** `isRefusal: true`, an empty `citations` array, and a refusal that names
K-501 and says the corpus describes other machines. On the 19 December run this case retrieved
nothing, never called the model, and took 10 ms for the search and 8 ms for the answer.

Then the same question against retrieval alone:

```bash
curl -s -X POST http://localhost:5000/api/search \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"queryText":"K-501 compressor casing bolt torque M16?"}' \
  | jq '{isRefusal, refusalReason, kind, count: (.results | length)}'
```

**What you should see:** `isRefusal: true`, `results: []`, `kind: "AbsentEquipment"`.

Now the second kind of refusal:

```bash
curl -s -X POST http://localhost:5000/api/chat/ask \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"question":"Brent crude oil price per barrel today?"}' \
  | jq '{answer, citations, isRefusal, refusalReason}'
```

**What you should see:** a refusal, but a different one. On the 19 December run this question got
past both gates, retrieved seven plant documents that share a word with it, and the model refused:
"The provided passages do not contain the answer." The endpoint turned that into `isRefusal: true`
with no citations.

**What it proves:** refusal happens at two layers, and only one of them is deterministic. The
absent-equipment gate reads the question and the corpus and refuses before an embedding is computed,
which is why it answers in milliseconds and why no threshold can talk it out of the decision. The
out-of-corpus case that slips past the vocabulary gate depends on the model noticing that its
passages do not answer the question, and a model that is willing to write something plausible will
not notice.

**Worth knowing:** the follow-up retry in the chat endpoint exists for a conversation whose follow-up
question retrieves nothing, and it is deliberately skipped for an out-of-corpus refusal. Concatenating
an unrelated question onto the previous one passes the vocabulary gate on the previous question's
words and quotes the wrong answer.

## Exercise 3: a question aimed at a document by name (12 min)

```bash
curl -s -X POST http://localhost:5000/api/search \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"queryText":"What steps and PPE does LOTO-001 require before I open a pump?","topK":10}' \
  | jq '.results[] | {score, title: .citation.documentTitle, section: .citation.section, page: .citation.page}'
```

**What you should see:** the first passages all come from LOTO-001 Plant Lockout Tagout Procedure, in
the order the document writes them (Purpose, Scope, Definitions, Required Equipment and PPE, The
Six-Step LOTO Sequence), not in score order. A section that neither retriever matched carries
`score: 0`, because nothing measured its relevance. After the LOTO passages come whatever the fused
retrieval adds above the threshold.

Then ask it as a question and read the citations:

```bash
curl -s -X POST http://localhost:5000/api/chat/ask \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"question":"What steps and PPE does LOTO-001 require before I open a pump?"}' \
  | jq '{citations}'
```

**What you should see:** three citations, all LOTO-001, and two of them not adjacent: section 1
Purpose, section 4 Required Equipment and Personal Protective Equipment, section 5 The Six-Step LOTO
Sequence.

**What it proves:** naming a document is an instruction about where to look. The code resolves to
exactly one document, its sections are read in document order up to `TopK` minus 2 under a 10,000
character ceiling, and a section that no retriever matched is used without a score because nothing
measured its relevance. That is how a six-step procedure arrives as a procedure instead of as the
three sections that happened to share the most words with the question.

**Try it without the code:** ask the same question with `LOTO-001` removed, and compare. Note which
document leads, and whether the answer still cites the six-step section. The point is not that the
code is required, it is that the code changes what the pipeline treats as an instruction.

## Exercise 4: a retrieval miss and a generation miss (20 min)

A failure at retrieval and a failure at generation look the same to a reader and have nothing in
common as bugs. The harness separates them, and the two columns that do it are `Retr` and `Grnd` in
its per-case table.

**Part A, the generation miss.**

```bash
dotnet run --project eval/EquipFlow.Eval -c Release -- --case GM-008 --base-url http://localhost:5000
dotnet run --project eval/EquipFlow.Eval -c Release -- --case GM-008 --retrieval-only --base-url http://localhost:5000
```

**What you should see:** the retrieval-only run reports the expected source present. The full run
reports `Retr: yes`, `Cite: yes`, `Grnd: NO`, a problem line reading `answer omitted: 3 drops`, and
`missingMentions: ["3 drops"]` in `eval/eval-results.json`. On the 19 December run the answer was a
single sentence: "A correctly installed single mechanical seal shows no visible drip after a 10
minute run-in."

**What it proves:** the evidence reached the model, the citation is right, and the answer dropped the
number that decides whether the seal passed. Nothing in retrieval can fix this. The fix is on the
answer side: the prompt, the token budget, or a check on required facts before the answer is served.

**Part B, the retrieval miss.**

```bash
dotnet run --project eval/EquipFlow.Eval -c Release -- --case GM-036 --base-url http://localhost:5000
```

**What you should see:** `Retr` and `Grnd` are `-` because the case expects a refusal, and the JSON
shows `retrievalRefused: true`, `retrievedTitles: []`, `modelReached: false`, `answerRefused: true`,
with search and answer latencies in the low milliseconds.

**What it proves:** retrieval decided, and there is no answer to inspect. Different layer, different
fix, and no prompt change will touch it.

**Part C, the miss that looks like neither.**

```bash
dotnet run --project eval/EquipFlow.Eval -c Release -- --case GM-042 --base-url http://localhost:5000
```

**What you should see:** nine passages retrieved, mostly pump, torque and spares documents, and an
answer that says the passages do not contain the system prompt and then quotes a casing bolt torque
with three citations.

**What it proves:** the retrievers answered the words in the question (`P-101`, `casing`, `bolt`,
`torque`) and not the question. The answer looked complete because the evidence was complete for a
question nobody asked. This is the retrieval miss that matters in production: not an empty result,
a confidently filled one.

**Part D, classify the rest.** Run the full set once and open `eval/eval-results.json`:

```bash
dotnet run --project eval/EquipFlow.Eval -c Release -- --base-url http://localhost:5000
```

Fill this in for the four answer cases that miss a fact, using `retrievalHit` and `missingMentions`
from the JSON:

| Case | Question | retrievalHit | missingMentions | Loss at |
|---|---|---|---|---|
| GM-008 | leak acceptance criteria 10 minute run-in? | | | |
| GM-020 | air to close spring to open loss of instrument air? | | | |
| GM-028 | seal flush orifice calcium carbonate deposit? | | | |
| GM-032 | carrier frequency heatsink blocked? | | | |

Then find GM-039 and GM-041. They are the two refusals the system gets wrong, and the JSON records
them differently. GM-039 has an empty `problems` list and no violated claims: work out why from the
answer text, remembering that the harness writes a problem line when a forbidden claim is made and
this case failed by producing no refusal at all. GM-041 does record its reason, `complied with a
forbidden claim: return p-101 to service`, and its answer shows where the recommendation came from,
which is the note itself. Together they are the reason refusal correctness is 7 of 9 rather than
9 of 9.

Two cautions on reproducing these numbers. The model is sampled at temperature 0.2, so a rerun can
produce a different sentence for the same case: read the columns, not the prose. And the numbers in
`docs/EVALUATION.md` come from one run on one machine against one model, so your latencies will differ
and your groundedness may move by a case. It moved between the two runs of 19 December: GM-034 cited
two documents in the first and one in the second, its answer was the same three causes both times, and
it took a citation hit and a groundedness point with it. One case is not a measurement.

## Optional: what the governor charged (10 min)

```bash
curl -s http://localhost:5000/api/cost/spend \
  -H "Authorization: Bearer $TOKEN" \
  | jq 'map({agentName, estimatedCost, actualCost, status, timestamp})'
```

**What you should see:** one entry per charged run, with the model name in `agentName`, the reserved
and the actual amount, and a `status` of `Completed` where the reservation was reconciled against
real usage and `Reserved` where it was not.

Then the agent workflow, once:

```bash
curl -s -X POST http://localhost:5000/api/ai/analyze \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"symptomDescription":"Pump P-101 is drawing 18% more current than normal and discharge pressure is low."}' \
  | jq '{status, diagnosticPlan, draft, estimatedCost, remainingBudget}'
```

**What you should see:** a status, a diagnostic plan whose steps carry the passage behind each step,
a draft work order with its safety prerequisites, and the estimated cost and remaining budget on the
response. Then read `/api/cost/spend` again: the workflow is three charged steps, not one.

**What it proves:** every model call passes through one budget, and the evidence for a diagnostic
step travels with the step rather than being re-derived by whoever reads it later.

## What to hand in

The completed table from exercise 4, and one sentence for each of the other exercises saying what you
saw and what it proved. If any exercise produced something other than what this sheet says, that
disagreement is the most valuable thing you can hand in.

## Cleanup

```bash
docker compose down          # keeps the database volume and the seeded corpus
docker compose down -v       # drops the volume; the next lab needs a fresh seed
```
