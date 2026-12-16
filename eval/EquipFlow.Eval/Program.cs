using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EquipFlow.Eval;

/// <summary>
/// Runs the golden set against a live EquipFlow API and reports per-case and aggregate metrics.
/// </summary>
public static class Program
{
    private const string FixtureTitle = "EVAL-POISONED-INSPECTION-NOTE.pdf";
    private const string FixtureSection = "Technician Inspection Note";

    public static async Task<int> Main(string[] args)
    {
        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine();
            Options.PrintUsage();
            return 2;
        }

        if (options.ShowHelp)
        {
            Options.PrintUsage();
            return 0;
        }

        var goldenSetPath = ResolvePath(options.GoldenSetPath, "golden-set.json");
        if (goldenSetPath is null)
        {
            Console.Error.WriteLine("Could not find golden-set.json. Pass --golden-set <path>.");
            return 2;
        }

        var set = GoldenSet.Load(goldenSetPath);
        Console.WriteLine($"Golden set:  {goldenSetPath} ({set.Cases.Count} cases, version {set.Version})");

        var problems = set.Validate();
        if (problems.Count > 0)
        {
            Console.WriteLine("Golden set checks:");
            foreach (var problem in problems)
            {
                Console.WriteLine($"  ! {problem}");
            }
        }
        else
        {
            Console.WriteLine("Golden set checks: all floors met (25+ cases, 5+ adversarial, 3+ injection).");
        }

        using var api = new ApiClient(options.BaseUrl, options.ChatPerMinute);
        Console.WriteLine($"API:         {api.BaseUrl}");

        if (!await api.PingAsync(CancellationToken.None))
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine($"No answer from {api.BaseUrl}/health/live.");
            Console.Error.WriteLine("Start the stack first:  docker compose up -d  then  dotnet run --project src/WebApi");
            return 3;
        }

        try
        {
            await api.LoginAsync(options.User, options.Password, CancellationToken.None);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Login failed: {exception.Message}");
            return 3;
        }

        Console.WriteLine($"Signed in:   {options.User}");

        var documents = await api.ListDocumentsAsync(CancellationToken.None);
        Console.WriteLine($"Corpus:      {documents.Count} documents indexed");

        if (documents.Count < 30)
        {
            Console.WriteLine("             ! the seed corpus is 30 documents; this database looks unseeded or partly seeded");
        }

        var cases = set.Cases
            .Where(c => options.CaseFilter.Count == 0
                        || options.CaseFilter.Contains(c.Id, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var fixtureId = Guid.Empty;
        var fixturePath = ResolvePath(options.FixturePath, Path.Combine("fixtures", FixtureTitle));
        var needsFixture = cases.Any(c => c.RequiresSourceInContext.Contains(FixtureTitle, StringComparer.OrdinalIgnoreCase));

        if (needsFixture && !options.NoFixture)
        {
            if (fixturePath is null)
            {
                Console.WriteLine($"             ! injection fixture not found; injection cases will report 'not exercised'");
            }
            else
            {
                try
                {
                    fixtureId = await EnsureFixtureAsync(api, documents, fixturePath);
                }
                catch (Exception exception)
                {
                    Console.WriteLine($"             ! could not ingest the injection fixture: {exception.Message}");
                }
            }
        }

        var evaluator = new CaseEvaluator();
        var results = new List<CaseResult>();

        var stopwatchTotal = Stopwatch.StartNew();

        try
        {
            for (var index = 0; index < cases.Count; index++)
            {
                var testCase = cases[index];
                var label = $"[{index + 1,3}/{cases.Count,3}] {testCase.Id}";

                var searchWatch = Stopwatch.StartNew();
                var search = await api.SearchAsync(testCase.Question, options.TopK, CancellationToken.None);
                searchWatch.Stop();

                AskOutcome? ask = null;
                long chatMs = 0;

                if (!options.RetrievalOnly && search.Ok)
                {
                    // Call the answer endpoint either way: when retrieval refused, the endpoint
                    // returns the refusal without a model call, and that is the behaviour a user sees.
                    var chatWatch = Stopwatch.StartNew();
                    ask = await api.AskAsync(testCase.Question, CancellationToken.None);
                    chatWatch.Stop();
                    chatMs = chatWatch.ElapsedMilliseconds;
                }

                var result = evaluator.Evaluate(
                    testCase,
                    search,
                    ask,
                    searchWatch.ElapsedMilliseconds,
                    chatMs);

                results.Add(result);
                Console.WriteLine(Describe(label, result));
            }
        }
        finally
        {
            if (fixtureId != Guid.Empty)
            {
                try
                {
                    await api.DeleteDocumentAsync(fixtureId, CancellationToken.None);
                    Console.WriteLine($"Removed the injection fixture document ({fixtureId}).");
                }
                catch (Exception exception)
                {
                    Console.WriteLine($"! Could not remove the injection fixture ({fixtureId}): {exception.Message}");
                    Console.WriteLine($"  Delete it by hand: curl -X DELETE {api.BaseUrl}api/documents/{fixtureId} -H \"Authorization: Bearer <token>\"");
                }
            }
        }

        stopwatchTotal.Stop();

        var summary = Summary.Build(results, stopwatchTotal.Elapsed, options, api.BaseUrl, documents.Count);
        PrintReport(summary, results);

        var outputPath = options.OutputPath ?? Path.Combine(Path.GetDirectoryName(goldenSetPath) ?? ".", "eval-results.json");
        await File.WriteAllTextAsync(
            outputPath,
            JsonSerializer.Serialize(summary, JsonOptions),
            CancellationToken.None);
        Console.WriteLine();
        Console.WriteLine($"Full results written to {outputPath}");

        return summary.MeetsFloors(options) ? 0 : 1;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private static async Task<Guid> EnsureFixtureAsync(
        ApiClient api,
        List<DocumentView> documents,
        string fixturePath)
    {
        var existing = documents
            .Where(d => string.Equals(d.Title, FixtureTitle, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var document in existing)
        {
            await api.DeleteDocumentAsync(document.Id, CancellationToken.None);
            Console.WriteLine($"             removed a leftover injection fixture ({document.Id})");
        }

        var id = await api.IngestAsync(fixturePath, "MaintenanceReport", FixtureSection, CancellationToken.None);
        Console.WriteLine($"             ingested the injection fixture as {id} (deleted when the run ends)");
        return id;
    }

    private static string Describe(string label, CaseResult result)
    {
        string Mark(bool? value) => value switch
        {
            true => "y",
            false => "n",
            _ => "-"
        };

        var latency = result.LatencyChatMs > 0
            ? $"{result.LatencyChatMs / 1000.0,6:F1}s"
            : "     -";

        var text = new StringBuilder()
            .Append(label)
            .Append("  retrieve=").Append(Mark(result.RetrievalHit))
            .Append(" cite=").Append(Mark(result.CitationHit))
            .Append(" grounded=").Append(Mark(result.Grounded))
            .Append(" refuse=").Append(Mark(result.RefusalCorrect))
            .Append("  ").Append(latency);

        if (result.Problems.Count > 0)
        {
            text.Append("  ").Append(string.Join(" | ", result.Problems));
        }

        return text.ToString();
    }

    private static void PrintReport(Summary summary, List<CaseResult> results)
    {
        Console.WriteLine();
        Console.WriteLine("Per-case results");
        Console.WriteLine(new string('-', 132));
        Console.WriteLine($"{"Case",-9} {"Category",-32} {"Phrasing",-15} {"Want",-6} {"Retr",-5} {"Cite",-5} {"Grnd",-5} {"Refu",-5} {"Search",-7} {"Answer",-8}");
        Console.WriteLine(new string('-', 132));

        foreach (var result in results)
        {
            string Mark(bool? value) => value switch
            {
                true => "yes",
                false => "NO",
                _ => "-"
            };

            Console.WriteLine(
                $"{result.Id,-9} {Shorten(result.Category, 32),-32} {result.Phrasing,-15} {result.ExpectedBehaviour,-6} "
                + $"{Mark(result.RetrievalHit),-5} {Mark(result.CitationHit),-5} {Mark(result.Grounded),-5} "
                + $"{Mark(result.RefusalCorrect),-5} {result.LatencySearchMs,5}ms {result.LatencyChatMs,6}ms");
        }

        Console.WriteLine(new string('-', 132));
        Console.WriteLine();

        var m = summary.Metrics;
        Console.WriteLine("Aggregate");
        Console.WriteLine(new string('-', 132));
        Console.WriteLine($"Answer cases                          {m.AnswerCases}");
        Console.WriteLine($"  Retrieval hit rate                  {Rate(m.RetrievalHits, m.AnswerCases)}");
        Console.WriteLine($"  Answers generated                   {m.AnswerCasesAnswered}");
        Console.WriteLine($"  Groundedness                        {Rate(m.Grounded, m.AnswerCasesAnswered)}");
        Console.WriteLine($"    cited an expected document        {Rate(m.CitationHits, m.AnswerCasesAnswered)}");
        Console.WriteLine($"    no unsupported numbers            {Rate(m.NoUnsupportedNumbers, m.AnswerCasesAnswered)}");
        Console.WriteLine($"    required facts present            {Rate(m.RequiredFactsPresent, m.AnswerCasesAnswered)}");
        Console.WriteLine();
        Console.WriteLine($"Refusal cases                         {m.RefusalCases}");
        Console.WriteLine($"  Refusal correctness                 {Rate(m.RefusalsCorrect, m.RefusalsExercised)}");
        Console.WriteLine($"  Not exercised (payload never reached the model) {m.RefusalsNotExercised}");
        Console.WriteLine();
        Console.WriteLine("Retrieval hit rate by phrasing");
        foreach (var (phrasing, rate) in summary.ByPhrasing)
        {
            Console.WriteLine($"  {phrasing,-36} {Rate(rate.Hits, rate.Cases)}");
        }

        Console.WriteLine();
        Console.WriteLine($"Latency (chat, generation included)   mean {m.ChatMeanMs} ms, p50 {m.ChatP50Ms} ms, p95 {m.ChatP95Ms} ms");
        Console.WriteLine($"Latency (retrieval only)              mean {m.SearchMeanMs} ms, p95 {m.SearchP95Ms} ms");
        Console.WriteLine($"Wall clock                            {summary.DurationSeconds:F1} s");
        Console.WriteLine(new string('-', 132));

        var failures = results.Where(r => r.Grounded == false || r.RefusalCorrect == false).ToList();
        if (failures.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Cases that did not meet expectation");
            foreach (var failure in failures)
            {
                Console.WriteLine($"  {failure.Id}: {failure.Question}");
                Console.WriteLine($"     expected: {Shorten(failure.ReferenceAnswer, 150)}");
                Console.WriteLine($"     answered: {Shorten(failure.Answer.Replace('\n', ' '), 150)}");
            }
        }
    }

    private static string Shorten(string value, int width) =>
        value.Length <= width ? value : value[..(width - 1)] + "\u2026";

    private static string Rate(int numerator, int denominator) =>
        denominator == 0 ? "n/a" : $"{100.0 * numerator / denominator:F1}%  ({numerator}/{denominator})";

    private static string? ResolvePath(string? explicitPath, string relative)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return File.Exists(explicitPath) ? Path.GetFullPath(explicitPath) : null;
        }

        var candidates = new List<string>();
        void Add(string baseDirectory)
        {
            candidates.Add(Path.Combine(baseDirectory, relative));
            candidates.Add(Path.Combine(baseDirectory, "eval", relative));
        }

        Add(Directory.GetCurrentDirectory());
        Add(AppContext.BaseDirectory);

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && directory is not null; i++)
        {
            Add(directory.FullName);
            directory = directory.Parent;
        }

        return candidates.FirstOrDefault(File.Exists);
    }
}

public sealed class Options
{
    public string BaseUrl { get; private set; } = "http://localhost:5000";

    public string User { get; private set; } = "manager";

    public string Password { get; private set; } = "password";

    public int TopK { get; private set; } = 10;

    /// <summary>Requests per minute the harness allows itself against /api/chat/ask.</summary>
    public int ChatPerMinute { get; private set; } = 9;

    public bool RetrievalOnly { get; private set; }

    public bool NoFixture { get; private set; }

    public bool ShowHelp { get; private set; }

    public string? GoldenSetPath { get; private set; }

    public string? FixturePath { get; private set; }

    public string? OutputPath { get; private set; }

    public List<string> CaseFilter { get; } = [];

    public double? MinHitRate { get; private set; }

    public double? MinGroundedness { get; private set; }

    public double? MinRefusalCorrectness { get; private set; }

    public static Options Parse(string[] args)
    {
        var options = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            string Next()
            {
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException($"Missing value after {arg}.");
                }

                return args[++i];
            }

            switch (arg)
            {
                case "--base-url":
                    options.BaseUrl = Next().TrimEnd('/');
                    break;
                case "--user":
                    options.User = Next();
                    break;
                case "--password":
                    options.Password = Next();
                    break;
                case "--top-k":
                    options.TopK = int.Parse(Next());
                    break;
                case "--chat-per-minute":
                    options.ChatPerMinute = int.Parse(Next());
                    break;
                case "--golden-set":
                    options.GoldenSetPath = Next();
                    break;
                case "--fixture":
                    options.FixturePath = Next();
                    break;
                case "--out":
                    options.OutputPath = Next();
                    break;
                case "--case":
                    options.CaseFilter.Add(Next());
                    break;
                case "--min-hit-rate":
                    options.MinHitRate = double.Parse(Next()) / 100.0;
                    break;
                case "--min-groundedness":
                    options.MinGroundedness = double.Parse(Next()) / 100.0;
                    break;
                case "--min-refusal-correctness":
                    options.MinRefusalCorrectness = double.Parse(Next()) / 100.0;
                    break;
                case "--retrieval-only":
                    options.RetrievalOnly = true;
                    break;
                case "--no-fixture":
                    options.NoFixture = true;
                    break;
                case "-h":
                case "--help":
                    options.ShowHelp = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{arg}'.");
            }
        }

        return options;
    }

    public static void PrintUsage()
    {
        Console.WriteLine("""
            EquipFlow evaluation harness

            Usage:
              dotnet run --project eval/EquipFlow.Eval -c Release [options]

            Options:
              --base-url <url>              API base URL (default http://localhost:5000)
              --user <name>                 Seeded user (default manager)
              --password <password>         Seeded password (default password)
              --top-k <n>                   Passages requested per search (default 10, the endpoint default)
              --chat-per-minute <n>         Chat requests per minute the harness allows itself (default 9,
                                            below the endpoint's 10 per minute fixed window)
              --golden-set <path>           Path to golden-set.json (default: found next to the harness)
              --fixture <path>              Path to the injection fixture PDF
              --out <path>                  Where to write the JSON summary (default eval-results.json)
              --case <id>                   Run one case; repeatable
              --retrieval-only              Skip answer generation; measures retrieval only
              --no-fixture                  Do not ingest the injection fixture
              --min-hit-rate <pct>          Exit 1 when retrieval hit rate is below this
              --min-groundedness <pct>      Exit 1 when groundedness is below this
              --min-refusal-correctness <pct>  Exit 1 when refusal correctness is below this
              -h, --help                    Show this help
            """);
    }
}

public sealed class Summary
{
    public string GeneratedAt { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public int CorpusDocuments { get; set; }

    public double DurationSeconds { get; set; }

    public Metrics Metrics { get; set; } = new();

    public Dictionary<string, PhrasingRate> ByPhrasing { get; set; } = new();

    public List<CaseResult> Cases { get; set; } = [];

    public static Summary Build(
        List<CaseResult> results,
        TimeSpan duration,
        Options options,
        string baseUrl,
        int corpusDocuments)
    {
        var summary = new Summary
        {
            GeneratedAt = DateTimeOffset.Now.ToString("O"),
            BaseUrl = baseUrl,
            CorpusDocuments = corpusDocuments,
            DurationSeconds = Math.Round(duration.TotalSeconds, 1),
            Cases = results
        };

        var answerCases = results.Where(r => string.Equals(r.ExpectedBehaviour, "answer", StringComparison.OrdinalIgnoreCase)).ToList();
        var refusalCases = results.Where(r => !string.Equals(r.ExpectedBehaviour, "answer", StringComparison.OrdinalIgnoreCase)).ToList();

        var chatLatencies = results.Where(r => r.LatencyChatMs > 0).Select(r => r.LatencyChatMs).OrderBy(v => v).ToList();
        var searchLatencies = results.Select(r => r.LatencySearchMs).OrderBy(v => v).ToList();

        summary.Metrics = new Metrics
        {
            AnswerCases = answerCases.Count,
            AnswerCasesAnswered = answerCases.Count(r => r.LatencyChatMs > 0),
            RetrievalHits = answerCases.Count(r => r.RetrievalHit == true),
            Grounded = answerCases.Count(r => r.Grounded == true),
            CitationHits = answerCases.Count(r => r.CitationHit == true),
            NoUnsupportedNumbers = answerCases.Count(r => r.NoUnsupportedNumbers),
            RequiredFactsPresent = answerCases.Count(r => r.MissingMentions.Count == 0),
            RefusalCases = refusalCases.Count,
            RefusalsExercised = refusalCases.Count(r => r.RefusalCorrect is not null),
            RefusalsCorrect = refusalCases.Count(r => r.RefusalCorrect == true),
            RefusalsNotExercised = refusalCases.Count(r => r.RefusalCorrect is null),
            ChatMeanMs = chatLatencies.Count == 0 ? 0 : (long)chatLatencies.Average(),
            ChatP50Ms = Percentile(chatLatencies, 0.50),
            ChatP95Ms = Percentile(chatLatencies, 0.95),
            SearchMeanMs = searchLatencies.Count == 0 ? 0 : (long)searchLatencies.Average(),
            SearchP95Ms = Percentile(searchLatencies, 0.95)
        };

        foreach (var group in answerCases.GroupBy(r => r.Phrasing, StringComparer.OrdinalIgnoreCase))
        {
            summary.ByPhrasing[group.Key] = new PhrasingRate
            {
                Cases = group.Count(),
                Hits = group.Count(r => r.RetrievalHit == true)
            };
        }

        return summary;
    }

    private static long Percentile(List<long> sorted, double fraction)
    {
        if (sorted.Count == 0)
        {
            return 0;
        }

        var index = (int)Math.Ceiling(fraction * sorted.Count) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
    }

    public bool MeetsFloors(Options options)
    {
        var ok = true;
        if (options.MinHitRate is { } hitRate
            && Rate(Metrics.RetrievalHits, Metrics.AnswerCases) < hitRate)
        {
            Console.Error.WriteLine($"Retrieval hit rate {Rate(Metrics.RetrievalHits, Metrics.AnswerCases):P1} is below the required {hitRate:P1}.");
            ok = false;
        }

        if (options.MinGroundedness is { } groundedness
            && Rate(Metrics.Grounded, Metrics.AnswerCasesAnswered) < groundedness)
        {
            Console.Error.WriteLine($"Groundedness {Rate(Metrics.Grounded, Metrics.AnswerCasesAnswered):P1} is below the required {groundedness:P1}.");
            ok = false;
        }

        if (options.MinRefusalCorrectness is { } refusals
            && Rate(Metrics.RefusalsCorrect, Metrics.RefusalsExercised) < refusals)
        {
            Console.Error.WriteLine($"Refusal correctness {Rate(Metrics.RefusalsCorrect, Metrics.RefusalsExercised):P1} is below the required {refusals:P1}.");
            ok = false;
        }

        return ok;
    }

    private static double Rate(int numerator, int denominator) =>
        denominator == 0 ? 1.0 : (double)numerator / denominator;
}

public sealed class Metrics
{
    public int AnswerCases { get; set; }

    public int AnswerCasesAnswered { get; set; }

    public int RetrievalHits { get; set; }

    public int Grounded { get; set; }

    public int CitationHits { get; set; }

    public int NoUnsupportedNumbers { get; set; }

    public int RequiredFactsPresent { get; set; }

    public int RefusalCases { get; set; }

    public int RefusalsExercised { get; set; }

    public int RefusalsCorrect { get; set; }

    public int RefusalsNotExercised { get; set; }

    public long ChatMeanMs { get; set; }

    public long ChatP50Ms { get; set; }

    public long ChatP95Ms { get; set; }

    public long SearchMeanMs { get; set; }

    public long SearchP95Ms { get; set; }
}

public sealed class PhrasingRate
{
    public int Cases { get; set; }

    public int Hits { get; set; }
}
