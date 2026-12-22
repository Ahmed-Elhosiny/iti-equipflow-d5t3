using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Agents;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Agentic.Orchestration;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.Budget.Services;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Application.WorkOrders.Ports;
using EquipFlow.WebApi.Endpoints;
using EquipFlow.Infrastructure.AI;
using EquipFlow.Infrastructure.Documents.Extractors;
using EquipFlow.Infrastructure.Extensions;
using EquipFlow.Infrastructure.Persistence;
using EquipFlow.Infrastructure.Persistence.Repositories;
using EquipFlow.Infrastructure.Search;
using EquipFlow.Infrastructure.Text;
using EquipFlow.WebApi.Middleware;
using EquipFlow.WebApi.Configuration;
using EquipFlow.WebApi.Options;
using EquipFlow.WebApi.Health;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using EquipFlow.Application.Options;
using EquipFlow.Application.Conversations.Ports;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// >>> SECURITY GUARD: Fail-fast in Production if JWT key is insecure <<<
var jwtKey = builder.Configuration["Jwt:Key"];
var defaultPlaceholder = "CHANGE_ME_TO_A_LONG_RANDOM_STRING_AT_LEAST_32_CHARS";

if (builder.Environment.IsProduction() &&
    (string.IsNullOrWhiteSpace(jwtKey) || jwtKey == defaultPlaceholder))
{
    throw new InvalidOperationException(
        "FATAL SECURITY MISCONFIGURATION: JWT signing key is missing or using the default placeholder in Production. " +
        "Please configure a strong, secure JWT__Key via environment variables or a secrets manager.");
}
// >>> END SECURITY GUARD <<<


// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EquipFlow API",
        Version = "v1",
        Description = "D5 Industrial Field Maintenance + T3 Cost Governor API"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a valid JWT bearer token."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document, "Bearer")] = new List<string>()
    });
});
builder.Services.AddAntiforgery();
builder.Services.AddMediatR(configuration =>
    configuration.RegisterServicesFromAssembly(typeof(SearchDocumentsQuery).Assembly));
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services.AddOptions<AgenticOptions>()
    .Bind(builder.Configuration.GetSection(AgenticOptions.SectionName));

builder.Services.AddOptions<BudgetOptions>()
    .Bind(builder.Configuration.GetSection(BudgetOptions.SectionName));

builder.Services.AddOptions<CostGovernorOptions>()
    .Bind(builder.Configuration.GetSection(CostGovernorOptions.SectionName));

// Configure Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed_ai", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 2;
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new { error = "Too many requests. Please try again later." }, token);
    };
});

// >>> CORS: allow the Angular dev server and the deployed front end <<<
// Origins come from configuration so the same image works locally and in deployment.
// Add every origin the UI is served from; a trailing slash will NOT match, so omit it.
const string CorsPolicyName = "EquipFlowUi";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:4200"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            // The chat endpoint returns the run id here; the UI needs it to follow a run.
            .WithExposedHeaders("X-Correlation-Id");
    });
});
// >>> END CORS <<<

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtSettings = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? new JwtOptions();

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtSettings.Key)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateIssuer = !string.IsNullOrWhiteSpace(jwtSettings.Issuer),
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = !string.IsNullOrWhiteSpace(jwtSettings.Audience),
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            // A deleted account is deactivated rather than removed, and the token it was holding is
            // still signed: without this check it would keep working until it expired. Refusing here
            // makes the deletion take effect on the next request.
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

                var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();

                if (!await EquipFlow.WebApi.Authentication.ActiveAccountGuard.IsUsableAsync(
                        users,
                        subject,
                        context.HttpContext.RequestAborted))
                {
                    context.Fail("This account is no longer active.");
                }
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Technician", policy => policy.RequireRole("Technician"));
    options.AddPolicy("Engineer", policy => policy.RequireRole("Engineer"));
    options.AddPolicy("Manager", policy => policy.RequireRole("Manager"));
    options.AddPolicy("Supervisor", policy => policy.RequireRole("Supervisor"));
});
builder.Services.AddHealthChecks()
    .AddNpgSql(
        builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection missing"),
        name: "postgres",
        tags: new[] { "db", "ready" })
    .AddCheck<LLMHealthCheck>(
        "llm_provider",
        tags: new[] { "ai", "ready" });

// Register DbContext for EF Core design-time tools
builder.Services.AddDbContext<EquipFlowDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection") ?? "Host=localhost;Database=equipflow",
        npgsqlOptions => npgsqlOptions.UseVector() // <--- THIS ENABLES PGVECTOR MAPPING
    ));
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddScoped<IAgentEventStore, AgentEventStore>();
builder.Services.AddScoped<IUserBudgetRepository, UserBudgetRepository>();
builder.Services.AddScoped<IWorkOrderRepository, WorkOrderRepository>();
builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
builder.Services.AddSingleton<ITextChunker, StructureAwareTextChunker>();
builder.Services.AddSingleton<IEmbeddingPort, OllamaEmbeddingAdapter>();
builder.Services.AddScoped<PdfDocumentExtractor>();
builder.Services.AddScoped<DocxDocumentExtractor>();
// Route extraction dynamically according to file extension (FR-1)
builder.Services.AddScoped<IDocumentExtractor, DocumentExtractorRouter>();

builder.Services.AddScoped<SymptomMatcherAgent>();
builder.Services.AddScoped<IAgent<SymptomMatchInput, SymptomMatchOutput>>(serviceProvider =>
    serviceProvider.GetRequiredService<SymptomMatcherAgent>());
builder.Services.AddScoped<DiagnosticSafetyPlannerAgent>();
builder.Services.AddScoped<IAgent<DiagnosticPlanInput, DiagnosticPlanOutput>>(serviceProvider =>
    serviceProvider.GetRequiredService<DiagnosticSafetyPlannerAgent>());
builder.Services.AddScoped<WorkOrderGeneratorAgent>();
builder.Services.AddScoped<IAgent<WorkOrderInput, WorkOrderOutput>>(serviceProvider =>
    serviceProvider.GetRequiredService<WorkOrderGeneratorAgent>());
builder.Services.AddSingleton<ICachePort, InMemorySemanticCacheAdapter>();
builder.Services.AddScoped<IModelRouter, EquipFlow.Infrastructure.LLM.BudgetAwareModelRouter>();
builder.Services.AddScoped<ITransactionManager, EfTransactionManager>();
builder.Services.AddScoped<ICostGovernor, CostGovernorService>();
builder.Services.AddHostedService<EquipFlow.Infrastructure.BackgroundServices.BudgetResetBackgroundService>();
builder.Services.AddHostedService<EquipFlow.Infrastructure.BackgroundServices.DanglingReservationSweepService>();
builder.Services.AddScoped<SequentialSupervisorOrchestrator>();
builder.Services.AddRagSearchInfrastructure();
builder.Services.AddScoped<IRunSpendRepository, RunSpendRepository>();
builder.Services.AddSingleton<ITokenEstimator, HeuristicTokenEstimator>();

builder.Services.AddLLMProviders(builder.Configuration);

// >>> LLM PROVIDER SELECTION: one config shape, everything under "Llm:" <<<
// A provider that is configured but cannot run stops the app here. Quietly substituting another
// provider is what made a placeholder OpenAI key look healthy: it answered from a dead Ollama while
// the startup line still printed a chain.
var llmSelection = LlmProviderSelection.Resolve(builder.Configuration);
var primaryProvider = llmSelection.Primary;
var fallbackProvider = llmSelection.Fallback;
var hasUsableOpenAiKey = llmSelection.HasUsableOpenAiKey;
var providerChain = llmSelection.Chain.ToList();
// >>> END LLM PROVIDER SELECTION <<<

builder.Services.AddScoped<ILLMProvider>(serviceProvider =>
    new ConfiguredLlmProvider(
        serviceProvider.GetRequiredService<EquipFlow.Application.Ports.LLM.ILLMProviderFactory>(),
        providerChain,
        serviceProvider.GetRequiredService<IOptions<AgenticOptions>>(),
        serviceProvider.GetRequiredService<IOptions<EquipFlow.Application.Options.OllamaOptions>>(),
        serviceProvider.GetRequiredService<IOptions<EquipFlow.Application.Options.LlmOptions>>(),
        serviceProvider.GetRequiredService<ILogger<ConfiguredLlmProvider>>()));

builder.Services.AddScoped<EquipFlow.Application.Ports.LLM.ILLMGenerationPort>(serviceProvider =>
    serviceProvider
        .GetRequiredService<EquipFlow.Application.Ports.LLM.ILLMProviderFactory>()
        .GetProvider(primaryProvider));

builder.Services.AddEquipFlowTools();
builder.Services.AddSingleton<IActiveRunRegistry, EquipFlow.Infrastructure.Agentic.ActiveRunRegistry>();
builder.Services.AddScoped<IUserRepository, EquipFlow.Infrastructure.Persistence.Repositories.UserRepository>();
builder.Services.AddScoped<IUserHistoryQuery, EquipFlow.Infrastructure.Persistence.Repositories.UserHistoryQuery>();
builder.Services.AddSingleton<IPasswordHasher, EquipFlow.Infrastructure.Persistence.PasswordHasherAdapter>();
builder.Services.AddScoped<EquipFlow.Application.Ports.IBudgetIncreaseRequestRepository, EquipFlow.Infrastructure.Persistence.Repositories.BudgetIncreaseRequestRepository>();
// Configure JSON serialization to use string names for enums instead of integers
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
// >>> EMBEDDING DIMENSION GUARD: Fail-fast on mismatch <<<
// The database migration 'ChangeEmbeddingDimensionsTo1024' enforces 1024-dim vectors.
// We must ensure the configured embedding model matches this to prevent silent data corruption.
var ollamaSection = builder.Configuration.GetSection("Llm:Ollama");
if (!ollamaSection.Exists()) ollamaSection = builder.Configuration.GetSection("Ollama");
var configuredModel = ollamaSection["EmbeddingModel"] ?? "mxbai-embed-large";

// Map of known models and their dimensions.
// If a user configures a model not in this list or with wrong dims, we block startup.
var knownModels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
{
    { "mxbai-embed-large", 1024 },
    { "nomic-embed-text", 768 },
    { "all-minilm", 384 },
    { "text-embedding-3-small", 1536 }, // OpenAI
    { "text-embedding-ada-002", 1536 }  // OpenAI
};

if (knownModels.TryGetValue(configuredModel, out int dims) && dims != 1024)
{
    throw new InvalidOperationException(
        $"FATAL CONFIGURATION ERROR: The database schema requires 1024-dimensional embeddings (mxbai-embed-large). " +
        $"The configured model '{configuredModel}' produces {dims}-dimensional vectors. " +
        $"Please update 'Llm:Ollama:EmbeddingModel' to 'mxbai-embed-large' or run a new migration to alter the vector column size.");
}
// >>> END EMBEDDING DIMENSION GUARD <<<

var app = builder.Build();

var isSeedMode = args.Any(argument => string.Equals(argument, "--seed", StringComparison.OrdinalIgnoreCase))
    || bool.TryParse(Environment.GetEnvironmentVariable("SEED_MODE"), out var seedMode)
        && seedMode;

if (isSeedMode)
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.MigrateAndSeedAsync();
    app.Logger.LogInformation("Seed completed. Exiting.");
    return;
}

app.Logger.LogInformation(
    "LLM provider chain: {Primary} -> {Fallback} (OpenAI key configured: {HasKey}).",
    primaryProvider,
    fallbackProvider,
    hasUsableOpenAiKey);

// Configure the HTTP request pipeline.
app.UseRouting();
app.UseCors(CorsPolicyName); // Must sit between routing and authorization, before any endpoint runs.
app.UseMiddleware<SecurityHeadersMiddleware>(); // Inject OWASP headers early
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter(); // Enforce rate limits after AuthZ so we can identify users if needed
app.UseAntiforgery();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Liveness probe: Only checks if the app is running (no dependencies)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Readiness probe: Checks critical dependencies (DB + LLM)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        });
        await context.Response.WriteAsync(json);
    }
});

// Full health check (all dependencies)
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        });
        await context.Response.WriteAsync(json);
    }
});

app.MapAuthEndpoints();
app.MapCostGovernorEndpoints();
app.MapDocumentsEndpoints();
app.MapSearchEndpoints();
app.MapChatEndpoints();
app.MapAiEndpoints();
app.MapEquipmentEndpoints();
app.MapMaintenanceEndpoints();
app.MapWorkOrderEndpoints();
app.MapConversationEndpoints();
app.MapUsersEndpoints();
app.MapMachinesEndpoints();

app.Run();

public partial class Program;

file sealed class ConfiguredLlmProvider(
    EquipFlow.Application.Ports.LLM.ILLMProviderFactory providerFactory,
    IReadOnlyList<string> providerChain,
    IOptions<AgenticOptions> agenticOptions,
    IOptions<EquipFlow.Application.Options.OllamaOptions> ollamaOptions,
    IOptions<EquipFlow.Application.Options.LlmOptions> llmOptions,
    ILogger<ConfiguredLlmProvider> logger) : ILLMProvider
{
    private readonly int _maxLlmRetries = agenticOptions.Value.MaxLlmRetries;
    private readonly int _baseDelayMs = agenticOptions.Value.LlmRetryBaseDelayMs;
    private readonly EquipFlow.Application.Options.OllamaOptions _ollama = ollamaOptions.Value;

    /// <summary>
    /// How long one attempt may take. Per attempt, so every retry and every provider in the chain
    /// gets this long, and a hung provider cannot hold the whole ask.
    /// </summary>
    private readonly TimeSpan _attemptTimeout =
        TimeSpan.FromSeconds(Math.Max(1, llmOptions.Value.RequestTimeoutSeconds));

    public async Task<CompletionResult> CompleteAsync(
        CompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        // CG-010 / ADR-004: Fail-closed at the provider boundary. No reservation token = no call.
        if (string.IsNullOrWhiteSpace(request.ReservationId))
        {
            throw new InvalidOperationException("ADR-004 Violation: LLM execution requires a valid Budget ReservationId.");
        }

        Exception? lastException = null;

        foreach (var providerName in providerChain)
        {
            var generationPort = providerFactory.GetProvider(providerName);
            var llmRequest = BuildRequest(request, providerName);

            for (int attempt = 0; attempt <= _maxLlmRetries; attempt++)
            {
                try
                {
                    var result = await CompleteWithinDeadlineAsync(
                        generationPort,
                        llmRequest,
                        providerName,
                        cancellationToken);

                    return new CompletionResult(
                        result.Content ?? string.Empty,
                        new TokenUsage(result.PromptTokens, result.CompletionTokens),
                        result.FinishReason,
                        result.ToolCalls?.Select(toolCall => new ToolCall(
                            toolCall.Id,
                            toolCall.Name,
                            toolCall.ArgumentsJson)).ToArray(),
                        result.ProviderName,
                        result.ModelIdentifier,
                        result.CostUsd);
                }
                catch (Exception ex) when (IsTransient(ex, cancellationToken) && attempt < _maxLlmRetries)
                {
                    var delay = TimeSpan.FromMilliseconds(_baseDelayMs * Math.Pow(2, attempt));
                    logger.LogWarning(ex, "Transient failure on {ProviderName} (attempt {Attempt}/{Max}). Retrying in {Delay}ms.",
                        providerName, attempt + 1, _maxLlmRetries, delay.TotalMilliseconds);
                    await Task.Delay(delay, cancellationToken);
                }
                catch (Exception ex) when (IsTransient(ex, cancellationToken))
                {
                    logger.LogWarning(ex, "Transient failure on {ProviderName} after {Max} retries. Moving to next provider.",
                        providerName, _maxLlmRetries);
                    lastException = ex;
                    break; // Break out of retry loop, move to next provider in cascade
                }
            }
        }

        throw new InvalidOperationException("All LLM providers in the fallback chain failed.", lastException);
    }

    public async IAsyncEnumerable<StreamingChunk> StreamAsync(
        CompletionRequest request,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
         // CG-010 / ADR-004: Fail-closed at the provider boundary. No reservation token = no call.
        if (string.IsNullOrWhiteSpace(request.ReservationId))
        {
            throw new InvalidOperationException("ADR-004 Violation: LLM execution requires a valid Budget ReservationId.");
        }

        Exception? lastException = null;

        foreach (var providerName in providerChain)
        {
            var generationPort = providerFactory.GetProvider(providerName);
            var llmRequest = BuildRequest(request, providerName);
            IAsyncEnumerable<EquipFlow.Application.Ports.LLM.LLMStreamChunk>? stream = null;

            for (int attempt = 0; attempt <= _maxLlmRetries; attempt++)
            {
                try
                {
                    stream = generationPort.StreamAsync(llmRequest, cancellationToken);
                    break; // Successfully initialized stream, break out of retry loop
                }
                catch (Exception ex) when (IsTransient(ex, cancellationToken) && attempt < _maxLlmRetries)
                {
                    var delay = TimeSpan.FromMilliseconds(_baseDelayMs * Math.Pow(2, attempt));
                    logger.LogWarning(ex, "Transient failure initializing stream on {ProviderName} (attempt {Attempt}/{Max}). Retrying in {Delay}ms.",
                        providerName, attempt + 1, _maxLlmRetries, delay.TotalMilliseconds);
                    await Task.Delay(delay, cancellationToken);
                }
                catch (Exception ex) when (IsTransient(ex, cancellationToken))
                {
                    logger.LogWarning(ex, "Transient failure initializing stream on {ProviderName} after {Max} retries. Moving to next provider.",
                        providerName, _maxLlmRetries);
                    lastException = ex;
                    break; // Break out of retry loop, move to next provider in cascade
                }
            }

            if (stream is null) continue;

            // Yielding happens outside the try-catch block to satisfy C# iterator rules
            await foreach (var chunk in stream.WithCancellation(cancellationToken))
            {
                yield return new StreamingChunk(chunk.DeltaContent ?? string.Empty, chunk.IsFinished);
            }

            yield break; // Successfully completed streaming from this provider
        }

        throw new InvalidOperationException("All LLM providers in the fallback chain failed.", lastException);
    }

    /// <summary>
    /// Calls one provider, and turns the attempt's own deadline into a failure the chain can act on.
    /// </summary>
    /// <remarks>
    /// The deadline cancels the attempt, not the request: the caller's token is linked in so a
    /// client that disconnects still cancels everything, and a cancellation that comes from the
    /// deadline is rethrown as <see cref="TimeoutException"/>, which <see cref="IsTransient"/>
    /// already treats the same way as a 503. Without the conversion the deadline would surface as
    /// an <see cref="OperationCanceledException"/> and read as the caller giving up, so it would
    /// neither be retried nor handed to the next provider.
    /// </remarks>
    private async Task<EquipFlow.Application.Ports.LLM.LLMResult> CompleteWithinDeadlineAsync(
        EquipFlow.Application.Ports.LLM.ILLMGenerationPort generationPort,
        EquipFlow.Application.Ports.LLM.LLMRequest llmRequest,
        string providerName,
        CancellationToken cancellationToken)
    {
        using var attemptDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        attemptDeadline.CancelAfter(_attemptTimeout);

        try
        {
            return await generationPort.CompleteAsync(llmRequest, attemptDeadline.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"{providerName} did not answer within {_attemptTimeout.TotalSeconds:F0} seconds.",
                exception);
        }
    }

    /// <summary>
    /// Whether a failed provider call is worth retrying, and worth trying on the next provider.
    /// </summary>
    /// <remarks>
    /// A provider that answered with a status code has told us what kind of failure this is, and that
    /// answer outranks the exception type: a 502 arrives as an HttpRequestException through
    /// EnsureSuccessStatusCode, and so does a 400. A 5xx means the provider is unavailable, so it is
    /// retried and then fallen back from. A 429 is a rate limit, which clears on its own, so it takes
    /// the same backoff and then falls back too. Anything else in the 4xx range is a problem with the
    /// request or the credentials: retrying it spends the same latency to fail again, and falling back
    /// hides it behind a second provider that will reject it the same way.
    /// </remarks>
    private static bool IsTransient(Exception ex, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        if (TryGetStatusCode(ex, out var statusCode))
        {
            return statusCode >= 500 || statusCode == 429;
        }

        return ex is HttpRequestException or TaskCanceledException or TimeoutException;
    }

    /// <summary>
    /// Reads an HTTP status code off an exception without depending on which client library threw it:
    /// HttpRequestException carries one, and the OpenAI SDK's ClientResultException carries one in a
    /// public Status property. A type that carries neither has no status to read.
    /// </summary>
    private static bool TryGetStatusCode(Exception ex, out int statusCode)
    {
        if (ex is HttpRequestException { StatusCode: { } httpStatusCode })
        {
            statusCode = (int)httpStatusCode;
            return true;
        }

        var property = ex.GetType().GetProperty(
                "Status", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            ?? ex.GetType().GetProperty(
                "StatusCode", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

        if (property?.GetValue(ex) is int value)
        {
            statusCode = value;
            return true;
        }

        statusCode = 0;
        return false;
    }

    public Task<EmbeddingResult> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Embeddings are provided by IEmbeddingPort.");

    public Task<ToolExecutionResult> ExecuteToolAsync(
        ToolCallRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Tools are dispatched by IToolDispatcher.");

    /// <summary>
    /// Builds the request one provider receives.
    /// </summary>
    /// <remarks>
    /// The model is resolved per provider: the OpenAI hop keeps whatever the request named (the
    /// proxy's "auto"), and the Ollama hop is asked for the model Ollama is configured to serve.
    /// One request model sent to both hops meant a fallback asked Ollama for a model it does not
    /// have, answered 404, and failed the ask instead of answering it.
    /// </remarks>
    private EquipFlow.Application.Ports.LLM.LLMRequest BuildRequest(
        CompletionRequest request,
        string providerName)
    {
        var messages = new List<EquipFlow.Application.Ports.LLM.ChatMessage>();
        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            messages.Add(new EquipFlow.Application.Ports.LLM.ChatMessage(
                EquipFlow.Application.Ports.LLM.ChatRole.System,
                request.SystemPrompt,
                null,
                null));
        }

        messages.Add(new EquipFlow.Application.Ports.LLM.ChatMessage(
            EquipFlow.Application.Ports.LLM.ChatRole.User,
            request.Prompt,
            null,
            null));

        return new EquipFlow.Application.Ports.LLM.LLMRequest(
            messages,
            request.Tools?.Select(tool => new EquipFlow.Application.Ports.LLM.ToolDefinition(
                tool.Name,
                tool.Description,
                tool.ParametersJsonSchema)).ToArray(),
            request.Temperature,
            request.MaxTokens,
            request.ReservationId,
            ResolveModel(providerName, request.Model));
    }

    private string? ResolveModel(string providerName, string? requestedModel) =>
        string.Equals(providerName, LlmProviderSelection.OllamaProviderKey, StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(_ollama.Model)
            ? _ollama.Model
            : requestedModel;
}
