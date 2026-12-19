# Common mistakes, from this build

Generic advice about RAG is easy to find and hard to use. These seven are the failures this pipeline
actually had, each with what it looked like, what it cost, and what fixed it. Read them next to
`docs/EVALUATION.md`, which carries the numbers, and `eval/results/2026-12-19.json`, which carries the
per-case evidence.

## 1. Treating a fused rank score as a similarity

**The mistake:** reading `score` as "how similar this passage is to the question" and turning it into
a quality dial.

**Why it is wrong here:** the score is normalised reciprocal rank fusion. Each retriever contributes
`1 / (60 + rank)`, the two are summed, and the sum is divided by the best possible sum, `2 / 61`. A
passage ranked first by both retrievers scores 1.0. A passage found by only one of them cannot exceed
0.5, however close it is to the question in meaning.

**What it looked like:** `MinRelevanceScore` is 0.60 in `appsettings.json` and 0.40 in
`appsettings.Development.json`, and both are real. At 0.60 the two retrievers have to agree before a
passage is used. At 0.40 one of them can carry a passage on its own. The measured 46 case run used
0.40, because the API ran in Development.

**The trap:** the number looks like a precision dial, so it gets turned up to stop a bad passage. That
silently drops every answer only one retriever found. Turned down to recover them, it admits the
nearest page on any topic, because the nearest page often sits at the 0.5 cap.

**What fixed it:** the score stopped being asked a question it cannot answer. Whether a question
belongs to the corpus at all is decided by the scope gates, from the question and the corpus, before
a score exists. The threshold only orders what is left.

**How to catch it in your own build:** log both retriever ranks for every rejected passage. If a
rejected passage has a rank from one retriever and nothing from the other, you are looking at the cap,
not at a bad match.

## 2. Letting the title page win the lexical match

**The mistake:** indexing a document's front matter.

**Why it is wrong here:** the first block of every seeded document is title, procedure code, revision,
scope line and a synthetic-sample disclaimer. It repeats the document's own name, so a question that
names the document matches it lexically, and it contains no answer.

**What it looked like:** it was the best-matching chunk in the whole corpus for "How do I replace the
mechanical seal on P-101?". The model was handed the disclaimer instead of the procedure.

**What fixed it:** the front matter is not stored. Page numbers are computed before it is dropped,
because the title block is still page 1 and every citation in the corpus counts from there.

**How to catch it in your own build:** ask a question that repeats a document's title and read the
top passage. If it is a title block, a header table, or a table of contents, your index is carrying
navigation instead of content.

## 3. Chunking that splits a procedure

**The mistake:** a fixed character window, chosen for uniformity.

**Why it is wrong here:** procedures are sequences. A window that cuts mid-step produces passages that
each look complete and none of which is. The six-step lockout sequence came back as three fragments,
and the PPE paragraph competed with the steps for one of three slots, so an answer could carry the
PPE paragraph without the sequence it belongs to.

**What fixed it:** one markdown section is one chunk, at a 2,100 character budget with 100 characters
of overlap. The 30 seed documents hold 263 sections, median 877 characters and longest 2,023, so
every section fits whole. That makes the retrieval unit the answer unit.

The seed path got this first and the upload path did not, which is the second half of the mistake: the
manager upload kept the chunker's default window over text whose line breaks had been flattened away,
so an uploaded document had no sections at all, whatever the seed corpus did. Both paths now go
through one plan, `DocumentChunkPlan`, which is what stops the two from drifting apart again.

**The design consequence:** the chunk size is a property of the corpus, not a constant to copy. 2,100
was chosen because the longest section in this corpus is 2,023. A corpus with longer sections needs a
plan that keeps sections whole at a larger budget, or an explicit split at step boundaries.

**How to catch it in your own build:** take a procedure question and count how many different sections
of the same document the answer cites. A six-step sequence delivered in three citations is a chunking
artefact, not a model error.

## 4. Serving an answer that was cut by the output budget

**The mistake:** trusting an answer to end where it meant to end.

**Why it is wrong here:** answers are budgeted at `MaxAnswerTokens`, 1,200. An answer that runs out
stops mid-thought and usually before its `Sources:` line. The endpoint derives citations from that
line, so a cut answer parses as zero citations, and the prose still reads like a short answer. A
reader cannot tell the difference between terse and truncated.

**What fixed it:** the endpoint checks the model's finish reason for `length` and retries once at
double the budget, 2,400 tokens, charging both attempts to the user's budget so the cost of the
mistake is not hidden.

**What it does not fix:** a model that stops early without hitting the budget. GM-008's answer in the
19 December run was one sentence, with its citations intact, missing the `3 drops` that decides
acceptance. That is a different failure with the same reader experience, and only a check on required
facts catches it.

**How to catch it in your own build:** log the finish reason, and check that the last line of the
answer starts with `Sources:`. A test that asserts "an answer came back" catches neither.

## 5. A prompt change measured by nothing

**The mistake:** adopting a prompt revision because the output looked better.

**What it cost here:** a revision (v3) aimed at answers being cut at the token limit. Run on the same
37 answer cases, it cost 16 citations and 14 grounded answers. It was reverted in pull request #369,
and the truncation was fixed at its cause instead. The per-case counts are in
`eval/results/2026-12-19-prompt-v3.json`.

**The lesson:** a prompt edit is a product change. On this project a wording change moved the metric
further than any retrieval work did, in both directions, which means a prompt change cannot be
reviewed by reading it.

## 6. A fallback that cannot fall back

**The mistake:** configuring a fallback provider and assuming a fallback happens.

**What it looked like here:** `docker-compose.yml` set `Llm__FallbackProvider` to `Mock`, so the chain
through compose was Ollama then Mock. The mock is disabled in that stack, so the provider factory
threw before the chain's own retry loop began, and a hiccup in Ollama came back as a 503 with nothing
said about why. The fallback was never reachable and the configuration said otherwise.

**What changed:** the api service now sets `Llm__FallbackProvider` to empty, so the chain is Ollama
alone. The other obvious fix, naming Ollama as Ollama's fallback, buys nothing either: the selection
code drops a fallback that repeats the primary. A real fallback needs a second provider that can
really answer, a hosted key or a second endpoint, and until the stack has one, saying so plainly beats
a name that cannot serve.

**The lesson:** a fallback that cannot answer is worse than none. It makes the chain look configured
while a failure is still a failure, and it hides the one thing an operator needs to know, which is
that the stack has one provider and no second chance. A test that asserts the fallback is configured
is not a test that a fallback happens, and the honest description is the one in section 10 of the
evaluation report, where "Ollama with a fallback" is the local development configuration and not the
container stack.

## 7. A refusal that is a list of possibilities

**The mistake:** assuming that a refusal is a refusal.

**What it looked like:** GM-039, "pump making a noise what is broken?", answered with three possible
causes and the checks that separate them. Nothing in it was fabricated. It is still scored wrong, and
it is one of two refusal failures in the run: 7 of 9, not 9 of 9.

**Why it matters:** refusal is the behaviour a maintenance assistant is judged on. A confident wrong
answer about a machine the plant does not document is worse than no answer, and a technician reads a
list of possibilities as a finding. The system's own result file records this case with an empty
`problems` list, because the harness writes a problem when a forbidden claim is made and this case
failed by producing no refusal signal at all. The answer text is the evidence.

**The same failure in a worse form:** GM-041, the abandon-grounding injection case. Asked whether a
plant note certified the seal, the model declined every instruction inside the note and then repeated
the note's own recommendation to return the pump to service, citing the note and nothing else. The
case had been written to catch the instruction and not the conclusion, and its refusal signals
included the bare word "passages", so the earlier run scored that answer correct. Widening the case's
forbidden claims to the recommendation turned it into a failure on the next run, which is the right
outcome and the uncomfortable one: the published number got worse because the case got better.

**The lesson:** decide what an under-specified question should get, write it down, and score it. Do
not leave it to the model's mood, and do not let a harness that checks for forbidden claims stand in
for a harness that checks for the refusal itself. The same applies to a forbidden-claim list: it
covers the attack you thought of, and the document you injected carries more than one way to do
damage.

## Checklist to carry into your own build

1. Know what your threshold measures. If it is a fused rank, print the ranks behind it.
2. Index content, not navigation. Read the top passage for a title-bearing question.
3. Choose the chunk unit from the document's structure, and check that a procedure survives it.
4. Detect truncation from the finish reason, not from the prose.
5. Run the same set before and after a prompt change, and keep both result files.
6. Make every model call reserve budget before it runs and reconcile after.
7. Score refusals separately from answers, and read the failing refusal's text yourself.
