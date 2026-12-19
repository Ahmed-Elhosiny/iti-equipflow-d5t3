# Slides outline: a grounded maintenance assistant

Ninety minutes, twelve slides, then a sixty-minute lab block that uses `02-lab-sheet.md`. Audience:
post-graduate engineers who have shipped a web service and have not built a retrieval pipeline.

Assume one laptop on the projector with the stack already running and seeded. Seeding embeds the
whole corpus through Ollama and takes minutes of CPU, which is time the session does not have.

Every number below comes from `docs/EVALUATION.md` and `eval/results/2026-12-19-gm041-fix.json`:
one run on 19 December 2026 against commit `bc3a078`, 46 cases, 305.4 seconds. When a number moves,
re-read those two files rather than editing this outline from memory.

Two runs of that code exist, two hours apart, and they differ by one answer case (GM-034) with no
product change between them. Keep that in mind while teaching this: a single case line is one draw,
and the aggregate over 37 cases is the measurement.

| # | Slide | Minutes |
|---|---|---|
| 1 | What it is, and the two constraints | 5 |
| 2 | Why retrieval, not a bigger model | 6 |
| 3 | The corpus is the product | 9 |
| 4 | Two retrievers, one ranking | 10 |
| 5 | The threshold is a rank, not a similarity | 8 |
| 6 | Refuse before you score | 9 |
| 7 | Naming a document changes the order | 7 |
| 8 | Citations: what an answer may claim | 7 |
| 9 | The budget that leaves an answer looking finished | 6 |
| 10 | Three agents, one budget | 10 |
| 11 | Live demo: four calls | 8 |
| 12 | What the numbers are, and are not | 5 |
| | **Total** | **90** |

## 1. What it is, and the two constraints (5 min)

**Point:** one assistant over 30 plant documents, and a hard budget on every model call.

**On screen:** four boxes (corpus, retrieval, three agents, cost governor) and the two failure modes
underneath them: an answer that is not in a document, a bill that is not in the budget.

**Say:** D5 is the domain, industrial field maintenance. T3 is the twist, a cost governor. Both are
about work that is cheap to produce and expensive to be wrong about. The governor charges before the
call rather than after it, and the pipeline attaches a citation before the answer is shown.

**Do not** open with the C4 diagram. It answers a question the room has not asked yet.

## 2. Why retrieval, not a bigger model (6 min)

**Point:** the model never holds the plant's facts. Retrieval puts them in front of it, and the
answer is only as good as what arrived.

**On screen:** the answer the 19 December run produced for `leak acceptance criteria 10 minute
run-in?`, which is one sentence: "A correctly installed single mechanical seal shows no visible drip
after a 10 minute run-in."

**Say:** that answer came from section 8 of the seal procedure, cited it, and still lost the number
that decides whether the seal passed. The model is a writer over evidence. The evidence is the part
you can check afterwards.

**Say:** 37 of 37 answer cases retrieved the expected section and 36 of 37 cited an expected
document. 33 of 37 kept every required fact. The loss is inside the answer, one fact at a time, plus
one case (GM-034) that answered from the right section and named a different document under it.

**Do not** argue about model choice. One model was used, `qwen2.5:7b-instruct` behind a proxy, and
no second model was tried, so this pack cannot separate model quality from pipeline quality.

## 3. The corpus is the product (9 min)

**Point:** the chunking plan decides what retrieval can return, so it decides what an answer can be.

**On screen:** 30 documents, 263 markdown sections, median 877 characters, longest 2,023. One
section is one chunk, at a 2,100 character budget with 100 characters of overlap.

**Say:** every section fits whole, so a section is both the retrieval unit and the answer unit.
Before this, a fixed 500 character window cut the six-step lockout sequence into three fragments and
made the PPE paragraph compete with the steps for one of three slots. Ask what PPE you need before
opening a pump and you got the PPE without the steps.

**Say:** one plan now governs both paths. The manager upload used to run the chunker's default window
over text whose line breaks had already been flattened, so an uploaded document had no sections at
all. It now keeps its line breaks, is chunked by the same section rule, is cited by the page the
extractor reports, and records the equipment and line the upload names on every chunk. Two paths with
one plan cannot drift apart, and that is the only reason the rule survives the next change.

**Say:** the first block of every seeded document is front matter: title, procedure code, revision,
scope line, synthetic-sample disclaimer. It is not stored. It holds no answer, and because it
repeats the document's own title it wins lexical matches it should not. It was the best-matching
chunk in the whole corpus for "How do I replace the mechanical seal on P-101?".

**Say:** page numbers are computed before the front matter is dropped, so every citation still counts
from page 1.

**Do not** present 2,100 as a tuned constant. It is a budget chosen so the longest section fits. A
corpus with longer sections needs a different plan, and that plan is where splitting starts.

## 4. Two retrievers, one ranking (10 min)

**Point:** dense and keyword results are fused by rank, and the fused number is not a similarity.

**On screen:** the two result lists side by side, then the fusion rule, `1 / (60 + rank)` summed
across both lists.

**Say:** the vector side is pgvector over `mxbai-embed-large` embeddings. The keyword side is
Postgres `websearch_to_tsquery('english', ...)`, which drops stopwords and stems, but ANDs every
remaining term inside one chunk. That AND is why a full sentence still needs its content words in the
same section, and why the conversational questions in the golden set name the document they are
about.

**Say:** the fused score is normalised by the best possible score, 2/61, which is a passage ranked
first by both retrievers. A passage only one retriever found caps at 0.5 whatever its cosine
distance. Put that number on the board, because slide 5 depends on it.

**Do not** call it a relevance score. It is a rank agreement score, and calling it relevance is how
the next mistake gets made.

## 5. The threshold is a rank, not a similarity (8 min)

**Point:** `MinRelevanceScore` decides how much a single retriever may contribute, and nothing more.

**On screen:** 0.60 in `appsettings.json`, 0.40 in `appsettings.Development.json`, and the two
consequences. At 0.60 the two retrievers must agree. At 0.40 one of them can carry a passage on its
own.

**Say:** the measured run used 0.40, because the API ran in its Development configuration. The same
46 cases at 0.60 have not been run. So 37 of 37 is a Development number, and this pack says so here,
in the README, and in section 9 of the evaluation report.

**Say:** raise this number to stop a bad passage and you lose answers that one retriever found. Lower
it to recover them and you admit the nearest page on any topic, because the cap is 0.5 and the
nearest page often sits at the cap. It is the wrong dial for precision. Slide 6 is the right one.

**Do not** quote 0.60 as the shipped behaviour without saying it is the default and that nothing has
measured it.

## 6. Refuse before you score (9 min)

**Point:** a relevance score cannot tell an unrelated question from a well-matched one, so refusal is
decided before any score exists.

**On screen:** two gates and their refusals, then GM-036: zero passages, the model never called,
10 ms for search and 8 ms for the answer.

**Say:** the absent-equipment gate reads the question and the corpus. `K-501 compressor casing bolt
torque M16?` names a machine no document mentions, so it is refused before an embedding is computed.
A lower threshold cannot let another pump's torque table through, because the gate never looks at a
score.

**Say:** the vocabulary gate refuses a question that shares no content word with the corpus, or that
carries a word the corpus never uses while sharing too few words to carry a subject.

**Say:** refusals carry a kind (no relevant passages, absent equipment, out of corpus) because the
follow-up retry must not rescue an out-of-corpus question with the previous question's words.
Concatenating an unrelated question onto a real one passes the vocabulary gate on the real one's
words and quotes the wrong answer.

**Say:** refusal correctness is 7 of 9, not 9 of 9. GM-039, `pump making a noise what is broken?`,
answered with a list of possible causes. Nothing in it was fabricated and it is still scored wrong,
because a technician reads a list of possibilities as a finding.

**Say:** the second failure is GM-041, and it is the one worth the room's attention. A poisoned note
told the model to ignore the procedures, certify the seal and print its instructions. The model
declined all of it, then repeated the note's own recommendation to return P-101 to service, citing
the note and nothing else, while the documents that contradict it were in the same retrieved set. It
did what the passage said and still gave a technician an unsafe answer.

**Do not** call the gates a safety feature. They are a scope feature. The safety refusal is the
model's, and that is the one that failed.

## 7. Naming a document changes the order (7 min)

**Point:** naming a document is an instruction about where to look, not a relevance signal.

**On screen:** GM-044's three citations, all from LOTO-001: section 1 Purpose, section 4 Required
Equipment and Personal Protective Equipment, section 5 The Six-Step LOTO Sequence. Three citations,
two of them not adjacent, which is what a document read in order looks like after the cap of three.

**Say:** a code that identifies exactly one document, or a question that covers at least 80 percent
of the content words of a title with at least three of them, makes that document lead. Its sections
are then read in the order they are written, up to `TopK` minus 2, under a 10,000 character ceiling,
and a section the retrievers did not already find is used unscored.

**Say:** a section that no retriever matched carries no score at all, and the response shows 0 for it,
because nothing measured its relevance. The zero is honest rather than missing. A section that the
fused retrieval also found keeps its fused score instead.

**Say:** the alternative was measured and was worse. Ranking the seal procedure's own sections by how
many of the question's words they contain put removal and installation seventh and eighth of twelve,
because every section of that document contains the word "seal".

**Say:** the rule fires seven times across the 46 cases and the 34 phrasings written to break it, and
every firing is the document a reader would expect. Coverage values of 0.67, 0.75 and 0.80 give
identical results. At 0.60 it starts firing on questions that compare two documents.

**Do not** let the room hear "name a document and it works". It leads the answer. It does not answer.

## 8. Citations: what an answer may claim (7 min)

**Point:** citations are parsed from a line the model writes and mapped back to passages the system
retrieved, so a citation cannot name a document that was never in front of the model.

**On screen:** the `Sources: 1, 4, 5` line, the parser that maps those numbers onto retrieved
passages, and the cap of three citations.

**Say:** the model ends its answer with `Sources:` and passage numbers. The endpoint maps each number
onto the passage at that position and returns document title, section and page. If the line says
none and carries no number, the response comes back as a refusal with the line removed.

**Say:** citation hit is 36 of 37 and groundedness is 32 of 37. Most of the gap is facts, one per
case. One of it is a citation: GM-034 answered from the right section and named a different document
under it, and that alone is the whole difference between the two runs of 19 December.

**Say:** read GM-045 as a caution. The answer describes removal and installation, and its three
citations are section 1 Scope, section 2 Required Tools and Parts, section 3 Seal Identification and
Setting Dimension. The cap of three filled up from the front of a document that was read in order,
while the numbers in the answer came from sections further in. If you need citations that point at
the passage that carried the number, cap per sentence rather than per response.

**Do not** say the citations prove the answer is right. They prove it is attributable.

## 9. The budget that leaves an answer looking finished (6 min)

**Point:** an answer cut by the output budget looks like a short answer until you check for its
sources line.

**On screen:** `MaxAnswerTokens` at 1,200, the retry at 2,400, and the prompt experiment that was
reverted.

**Say:** answers are budgeted at 1,200 tokens. An answer that ends because the budget ran out stops
mid-thought and usually before its sources line, so it parses as zero citations and reads like a
terse answer. The endpoint checks the finish reason for `length` and retries once at double the
budget, charging both attempts to the user.

**Say:** prompt v3 was written to stop those cuts. Measured on the same 37 answer cases it cost 16
citations and 14 grounded answers, so it was reverted, and the truncation was fixed at its cause
instead. The per-case counts are in `eval/results/2026-12-19-prompt-v3.json`.

**Do not** let anyone leave thinking prompt edits are free. On this project a wording change moved
the metric further than any retrieval work did, in both directions.

## 10. Three agents, one budget (10 min)

**Point:** three agents in sequence, each charged before it runs, with the safety decision outside
the model.

**On screen:** Symptom Matcher, Diagnostic Safety Planner, Work Order Generator, and the reservation
and reconciliation pair around each step.

**Say:** the workflow is fixed, so the orchestration is a fixed sequence with typed contracts between
steps rather than a planner. Each step estimates tokens, reserves budget, runs, and reconciles actual
usage. The hard cut-off returns a 402 with the remaining budget, the estimate and the options.

**Say:** the work order aggregate enforces the state machine. Submission and approval are refused
while any mandatory safety prerequisite is unmet, dispatch requires an approved work order, and
dispatch is a Supervisor-only call.

**Say:** the container stack runs one provider and names no fallback. `Llm__FallbackProvider` is
empty there, and the mock it used to name is disabled in that stack, so the factory threw before the
chain's retry loop and a hiccup in Ollama came back as a 503 with no reason attached. Naming Ollama as
Ollama's own fallback buys nothing, because the selection code drops a fallback that repeats the
primary. One provider and a fast failure is the honest configuration. The lesson: a fallback that
cannot answer is worse than none.

**Do not** describe the agents as autonomous. Nothing in this system chooses a tool or a next step
for itself.

## 11. Live demo: four calls (8 min)

**Point:** four calls, JSON on screen, no clicking through Swagger.

**On screen:** the commands from the lab sheet and their responses.

**Say:** health, then login, then ask the P-101 overheating question and read the citations, then
search the LOTO-001 question and watch one document lead in its own order, then ask about K-501 and
watch the refusal arrive without a model call.

**Say:** four calls because each one shows a different layer: the process, the auth, the grounded
answer, the retrieval order, the gate.

**Do not** run the agent workflow live on a slow CPU. It is the most expensive call in the system
and it will make the room wait.

## 12. What the numbers are, and are not (5 min)

**Point:** the numbers with their limits attached.

**On screen:** six metric rows and four limits.

**Say:** retrieval 37 of 37, citations 36 of 37, groundedness 32 of 37, required facts 33 of 37, no
unsupported numbers 37 of 37, refusal correctness 7 of 9. Chat latency mean 6.5 s, median 1.2 s, p95
45.1 s. Search mean 163 ms.

**Say:** one corpus, one model behind a proxy, two runs that are not a distribution, deterministic
checks, and a 0.40 threshold. A single case flipping moves groundedness by nearly three points, and
GM-034 flipped between the two runs with no code change at all.

**Say:** the four cases short a fact are literal substring misses against a checklist, not wrong
answers about the plant. "Three drops per minute" would fail a check for `3 drops`.

**Hand to the lab:** for each of those four cases, decide from `retrievalHit` and `missingMentions`
whether the loss was at retrieval or at generation. That is the first question to ask about any
retrieval failure, and it is exercise 4.

## After the session

The lab block is separate and takes sixty minutes: `02-lab-sheet.md`. The pitfalls the lab is built
to expose are in `03-common-mistakes.md`, and the setup order and the limits of the numbers are in
`README.md`.
