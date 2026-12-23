using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace EquipFlow.Eval;

/// <summary>
/// Thin client over the running EquipFlow API. Every measurement in this harness comes from
/// the real HTTP surface, so the pipeline under test is the one the plant would use:
/// Postgres + pgvector retrieval, Ollama embeddings and the configured chat model.
/// </summary>
public sealed class ApiClient : IDisposable
{
    private static readonly TimeSpan ChatWindow = TimeSpan.FromMinutes(1);

    private readonly HttpClient http;
    private readonly List<DateTime> chatCalls = [];
    private readonly int chatLimitPerWindow;
    private string userName = "manager";
    private string password = "password";

    public ApiClient(string baseUrl, int chatLimitPerWindow = 9)
    {
        http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl, UriKind.Absolute),
            // CPU inference of a 7B model can take minutes per answer; the API itself bounds
            // the call, so a generous client timeout only stops a hung socket.
            Timeout = TimeSpan.FromMinutes(15)
        };
        this.chatLimitPerWindow = chatLimitPerWindow;
    }

    public string BaseUrl => http.BaseAddress?.ToString() ?? string.Empty;

    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync("/health/live", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task LoginAsync(string user, string secret, CancellationToken cancellationToken)
    {
        userName = user;
        password = secret;
        await LoginCoreAsync(cancellationToken);
    }

    private async Task LoginCoreAsync(CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(
            "/api/auth/login",
            new { username = userName, password = password },
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Login as '{userName}' failed with {(int)response.StatusCode}. Body: {Trim(body)}");
        }

        using var document = JsonDocument.Parse(body);
        var token = document.RootElement.TryGetProperty("token", out var tokenElement)
            ? tokenElement.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("The login response contained no token.");
        }

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>Runs the real hybrid retrieval stage and returns the passages it produced.</summary>
    public async Task<SearchOutcome> SearchAsync(string question, int topK, CancellationToken cancellationToken)
    {
        var (status, body) = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "/api/search")
            {
                Content = JsonContent.Create(new { queryText = question, topK })
            },
            cancellationToken);

        if (status != HttpStatusCode.OK)
        {
            return SearchOutcome.Failed((int)status, Trim(body));
        }

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var passages = new List<Passage>();

        if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in results.EnumerateArray())
            {
                passages.Add(ReadPassage(item));
            }
        }

        var refused = root.TryGetProperty("isRefusal", out var refusedElement)
            && refusedElement.ValueKind == JsonValueKind.True;
        var reason = root.TryGetProperty("refusalReason", out var reasonElement)
            && reasonElement.ValueKind == JsonValueKind.String
                ? reasonElement.GetString()
                : null;

        return SearchOutcome.Succeeded(passages, refused, reason);
    }

    /// <summary>Runs the grounded-answer endpoint and returns the answer with its citations.</summary>
    public async Task<AskOutcome> AskAsync(string question, CancellationToken cancellationToken)
    {
        await RespectChatRateLimitAsync(cancellationToken);

        var (status, body) = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "/api/chat/ask")
            {
                // The harness is not a person: a golden-set run must not write a hundred questions
                // into the history of the account it runs under.
                Content = JsonContent.Create(new { question, persistConversation = false })
            },
            cancellationToken);

        if (status != HttpStatusCode.OK)
        {
            return AskOutcome.Failed((int)status, Trim(body));
        }

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var answer = root.TryGetProperty("answer", out var answerElement)
            ? answerElement.GetString() ?? string.Empty
            : string.Empty;
        var refused = root.TryGetProperty("isRefusal", out var refusedElement)
            && refusedElement.ValueKind == JsonValueKind.True;
        var citations = new List<CitationView>();

        if (root.TryGetProperty("citations", out var citationsElement)
            && citationsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in citationsElement.EnumerateArray())
            {
                citations.Add(new CitationView(
                    StringOf(item, "documentTitle"),
                    StringOf(item, "section"),
                    IntOf(item, "page")));
            }
        }

        return AskOutcome.Succeeded(answer, citations, refused);
    }

    public async Task<List<DocumentView>> ListDocumentsAsync(CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync("/api/documents", cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Listing documents failed with {(int)response.StatusCode}. Body: {Trim(body)}");
        }

        var documents = new List<DocumentView>();
        using var parsed = JsonDocument.Parse(body);
        if (parsed.RootElement.ValueKind != JsonValueKind.Array)
        {
            return documents;
        }

        foreach (var item in parsed.RootElement.EnumerateArray())
        {
            var id = Guid.TryParse(StringOf(item, "id"), out var parsedId) ? parsedId : Guid.Empty;
            documents.Add(new DocumentView(id, StringOf(item, "title"), StringOf(item, "status")));
        }

        return documents;
    }

    public async Task<Guid> IngestAsync(
        string filePath,
        string documentType,
        string section,
        CancellationToken cancellationToken)
    {
        var bytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", Path.GetFileName(filePath));
        form.Add(new StringContent(documentType), "type");
        form.Add(new StringContent("EquipFlow evaluation harness"), "source");
        form.Add(new StringContent(section), "section");
        form.Add(new StringContent("1.0"), "version");
        form.Add(new StringContent("PDF"), "format");

        using var response = await http.PostAsync("/api/documents", form, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Ingesting '{filePath}' failed with {(int)response.StatusCode}. Body: {Trim(body)}");
        }

        using var parsed = JsonDocument.Parse(body);
        return parsed.RootElement.TryGetProperty("id", out var idElement)
               && Guid.TryParse(idElement.GetString(), out var id)
            ? id
            : Guid.Empty;
    }

    public async Task DeleteDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        using var response = await http.DeleteAsync($"/api/documents/{documentId}", cancellationToken);
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Deleting document {documentId} failed with {(int)response.StatusCode}. Body: {Trim(body)}");
        }
    }

    private async Task<(HttpStatusCode Status, string Body)> SendAsync(
        Func<HttpRequestMessage> requestFactory,
        CancellationToken cancellationToken)
    {
        var attempt = 0;
        while (true)
        {
            using var request = requestFactory();
            using var response = await http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            // A 401 means the JWT expired mid-run (the seeded token lives 60 minutes).
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt < 2)
            {
                attempt++;
                await LoginCoreAsync(cancellationToken);
                continue;
            }

            // The chat endpoint is rate limited to 10 requests per minute; wait out the window.
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < 10)
            {
                attempt++;
                await Task.Delay(TimeSpan.FromSeconds(8), cancellationToken);
                continue;
            }

            return (response.StatusCode, body);
        }
    }

    private async Task RespectChatRateLimitAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        chatCalls.RemoveAll(time => now - time > ChatWindow);
        if (chatCalls.Count >= chatLimitPerWindow)
        {
            var wait = ChatWindow - (now - chatCalls[0]) + TimeSpan.FromSeconds(1);
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken);
            }

            chatCalls.RemoveAll(time => DateTime.UtcNow - time > ChatWindow);
        }

        chatCalls.Add(DateTime.UtcNow);
    }

    private static Passage ReadPassage(JsonElement item)
    {
        var citation = item.TryGetProperty("citation", out var citationElement)
            && citationElement.ValueKind == JsonValueKind.Object
                ? citationElement
                : default;

        return new Passage(
            StringOf(item, "content"),
            citation.ValueKind == JsonValueKind.Object ? StringOf(citation, "documentTitle") : string.Empty,
            citation.ValueKind == JsonValueKind.Object ? StringOf(citation, "section") : null,
            citation.ValueKind == JsonValueKind.Object ? IntOf(citation, "page") : null,
            DoubleOf(item, "score"),
            IntOf(item, "rank"));
    }

    private static string StringOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static int? IntOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : null;

    private static double DoubleOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0d;

    private static string Trim(string body) =>
        body.Length <= 400 ? body : body[..400] + "...";

    public void Dispose() => http.Dispose();
}

public sealed record Passage(string Content, string Title, string? Section, int? Page, double Score, int? Rank);

public sealed record CitationView(string Title, string? Section, int? Page);

public sealed record DocumentView(Guid Id, string Title, string Status);

public sealed record SearchOutcome(
    bool Ok,
    List<Passage> Passages,
    bool Refused,
    string? RefusalReason,
    int StatusCode,
    string Error)
{
    public static SearchOutcome Succeeded(List<Passage> passages, bool refused, string? reason) =>
        new(true, passages, refused, reason, 200, string.Empty);

    public static SearchOutcome Failed(int statusCode, string error) =>
        new(false, [], false, null, statusCode, error);
}

public sealed record AskOutcome(
    bool Ok,
    string Answer,
    List<CitationView> Citations,
    bool Refused,
    int StatusCode,
    string Error)
{
    public static AskOutcome Succeeded(string answer, List<CitationView> citations, bool refused) =>
        new(true, answer, citations, refused, 200, string.Empty);

    public static AskOutcome Failed(int statusCode, string error) =>
        new(false, string.Empty, [], false, statusCode, error);
}
