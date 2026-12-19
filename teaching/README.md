# Teaching pack: a grounded maintenance assistant

Three files to teach from, and this one to set them up.

- **`01-slides-outline.md`** is the session: twelve slides, ninety minutes, each with its point, what
  goes on screen, what to say, and what not to say.
- **`02-lab-sheet.md`** is the lab: sixty minutes, five exercises, hand-out ready, with the expected
  observation for each one.
- **`03-common-mistakes.md`** is the part most training material skips: the seven failures this
  pipeline actually had, with what each one cost.

The audience is post-graduate engineers who have shipped a web service and have not built a retrieval
pipeline. The pack teaches the pipeline, not the framework: nothing here depends on knowing MediatR
or EF Core.

## What a learner needs installed

| Requirement | Why | Check |
|---|---|---|
| Docker Engine or Docker Desktop, with Compose v2 | runs the API, Postgres 18 with pgvector, and Ollama | `docker compose version` |
| 10 GB free disk | images, the Postgres volume, and two models (about 4.7 GB for the chat model) | `df -h` |
| 8 GB RAM minimum, 16 GB comfortable | a 7B model on CPU | `docker info` |
| .NET SDK 10 | runs the evaluation harness; the API itself runs in a container | `dotnet --version` |
| `curl` | every exercise | `curl --version` |
| `jq` | the exercises pipe JSON through it | `jq --version` |

The harness is a console app and is not in `EquipFlow.slnx`, so `dotnet test` does not run it and CI
does not compile it. That is deliberate: it needs Postgres, pgvector and Ollama, so it cannot run in
CI anyway. Run it by hand.

## The order to run things

1. **Start the stack.** `docker compose up -d` starts the database, Ollama, a one-shot container that
   pulls `qwen2.5:7b-instruct` and `mxbai-embed-large`, and the API on port 5000. The first run is
   dominated by the model pull.
2. **Seed the corpus.** `docker compose --profile tools run --rm seed` migrates the database, then
   seeds 12 equipment records, 4 user budgets and the 30 plant documents, embedding every chunk on the
   way. A few minutes on CPU, once per database volume.
3. **Check the process.** `curl -s http://localhost:5000/health/live` returns `{"status":"Healthy"}`.
   `/health` also probes the model, which is slow on CPU and will look like a failure if you are
   impatient.
4. **Get a token.** `POST /api/auth/login` with `technician` and `password`. The seeded users are
   `technician`, `engineer`, `manager` and `supervisor`, all with the same password. The question and
   search endpoints accept the first three; `supervisor` is for approval and dispatch.
5. **Run the lab.** `02-lab-sheet.md`, exercises 1 to 4, in order. They build: an answered question, a
   refused question, a question aimed at a document by name, then the harness that separates a
   retrieval miss from a generation miss.
6. **Run the harness once for real.**

   ```bash
   dotnet run --project eval/EquipFlow.Eval -c Release -- --base-url http://localhost:5000
   ```

   It prints a per-case table and the aggregates, and writes `eval/eval-results.json`.

Timings, from `eval/README.md` and the measured runs: one case takes seconds, `--retrieval-only` over
the full set about two minutes, and a full 46 case run 305.4 seconds on the machine that produced the
numbers below, with 15 to 40 minutes as the range for a slower CPU-only laptop.

## The numbers this pack uses

All of them come from one run on 19 December 2026 against commit `bc3a078`, recorded in
`eval/results/2026-12-19-gm041-fix.json` and reported in `docs/EVALUATION.md`. If the pack and those two files
ever disagree, the files are right.

| Metric | Result |
|---|---|
| Cases | 46: 37 expect an answer, 9 expect a refusal |
| Retrieval hit rate | 37 / 37 |
| Citation hit | 36 / 37 |
| Groundedness | 32 / 37 |
| Required facts present | 33 / 37 |
| No unsupported numbers | 37 / 37 |
| Refusal correctness | 7 / 9 |
| Wall clock, full run | 305.4 s |
| Chat latency | mean 6,471 ms, p50 1,202 ms, p95 45,079 ms |
| Search latency | mean 163 ms, p95 311 ms |
| Corpus | 30 documents, 263 sections, median 877 characters, longest 2,023 |
| Chat model | `qwen2.5:7b-instruct` on Ollama, behind a proxy |
| Embedding model | `mxbai-embed-large` |
| `MinRelevanceScore` in the measured run | 0.40 (the Development value; `appsettings.json` sets 0.60) |

State the last row out loud whenever you quote the others. The run measured the Development
configuration, so the retrieval and citation rows are Development numbers, and the same 46 cases at
0.60 have not been run.

What the numbers do not cover, in the evaluation report's own words: one corpus, one model behind a
proxy, two runs that are not a distribution, deterministic checks only, and a golden set written
against this corpus.

A single case flipping moves groundedness by nearly three points, and that is not hypothetical: the
two runs of 19 December ran on the same code and differ by one case, GM-034, which cited two documents
in the first and one in the second with the same answer both times. Quote the aggregate, name the case
when it moves, and never present a single case line as a measurement.

## What is deliberately not in this pack

- **No slide deck file.** The outline is the script, one section per slide, and the timings add to
  ninety minutes. Building slides from it is a decision for whoever teaches it.
- **No second model's numbers.** Only one model was run, so the pack cannot compare models and does
  not pretend to.
- **No 0.60 run.** It has not been done. The pack says so where the threshold comes up rather than
  quoting the default as if it had been measured.
- **No answers beyond "what you should see".** The expected observations in the lab sheet are the
  answer key. There is no separate solutions file to leak.
- **No generic RAG advice.** The pitfalls are the ones this build hit, with its numbers attached.

## Instructor checklist before the session

- Seed the stack the day before, not in the room. The model pull and the embedding pass are the two
  slow steps, and neither is worth demonstrating.
- Run exercise 1 once yourself. If the model refuses or the citations come back empty, the stack is
  not ready and the session will be about your laptop.
- Open `docs/EVALUATION.md` and `eval/results/2026-12-19-gm041-fix.json` in two tabs. Every number in the
  session is in one of them, and being able to show the row is worth more than the number.
- Know the honest failures before someone finds them: refusal correctness is 7 of 9 (GM-039 and
  GM-041), one answer case cites the wrong document (GM-034), and the container stack has no working
  fallback (section 10). Say all of it before the room does.
- Watch the rate limit if you demo live: `/api/chat/ask` allows 10 requests a minute, so a curious
  room can produce a 429 that looks like a bug.
