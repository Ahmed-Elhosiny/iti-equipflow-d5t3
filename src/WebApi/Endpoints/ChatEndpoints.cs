using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Conversations.Queries;
using EquipFlow.Application.Conversations.Queries.Dtos;
using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Prompts;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Budget.ValueObjects;
using EquipFlow.WebApi.Middleware;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace EquipFlow.WebApi.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/chat/ask", Ask)
            .WithName("AskManualQuestion")
            .WithTags("Chat")
            .WithSummary("Answer a question using retrieved plant-manual passages")
            .RequireAuthorization(policy => policy.RequireRole(
                "Technician",
                "Engineer",
                "Supervisor"))
            .RequireRateLimiting("fixed_ai")
            .Produces<ChatAskResponse>(StatusCodes.Status200OK)
            .Produces<BudgetRefusalDto>(StatusCodes.Status402PaymentRequired)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return endpoints;
    }

    private static async Task<IResult> Ask(
        HttpContext httpContext,
        ChatAskRequest request,
        ISender sender,
        ILLMProvider modelProvider,
        ICostGovernor costGovernor,
        ITokenEstimator tokenEstimator,
        ILoggerFactory loggerFactory,
        IOptions<OpenAIOptions> openAiOptions,
        IOptions<AgenticOptions> agenticOptions,
        AnswerSummaryWriter summaryWriter,
        CancellationToken cancellationToken)
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Question)] = ["A question is required."]
            });
        }

        ConversationDto? conversation = null;
        if (request.ConversationId.HasValue)
        {
            try
            {
                conversation = await sender.Send(
                    new GetConversationByIdQuery(request.ConversationId.Value, userId),
                    cancellationToken);
            }
            catch (InvalidOperationException)
            {
                return Results.NotFound();
            }
        }

        SearchDocumentsQueryResult searchResult;
        try
        {
            searchResult = await sender.Send(
                new SearchDocumentsQuery(request.Question),
                cancellationToken);

            // A follow-up question may be retried with the previous question's words when nothing
            // scored high enough. An out-of-corpus question must not be: retrying "how to bake a
            // cake" as "<previous question> how to bake a cake" passes the vocabulary gate on the
            // previous question's words, and the answer to that question gets quoted as the answer
            // to this one.
            if (HasPassages(searchResult) is false
                && searchResult.Kind != RefusalKind.OutOfCorpus)
            {
                var previousQuestion = conversation?.Messages
                    .Where(message => string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(message => message.CreatedAtUtc)
                    .Select(message => message.Content)
                    .LastOrDefault(content => !string.IsNullOrWhiteSpace(content));

                if (!string.IsNullOrWhiteSpace(previousQuestion))
                {
                    searchResult = await sender.Send(
                        new SearchDocumentsQuery($"{previousQuestion} {request.Question}"),
                        cancellationToken);
                }
            }
        }
        catch (HttpRequestException exception)
        {
            loggerFactory.CreateLogger(nameof(ChatEndpoints))
                .LogWarning(exception, "Chat retrieval failed for user {UserId}.", userId);
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "A grounded answer is unavailable.");
        }

        if (HasPassages(searchResult) is false)
        {
            var refusalReason = searchResult.RefusalReason
                ?? "No sufficiently relevant documents found for the given query.";
            return Results.Ok(new ChatAskResponse(
                Guid.Empty,
                refusalReason,
                [],
                IsRefusal: true,
                RefusalReason: refusalReason));
        }

        var evidence = string.Join(
            "\n\n",
            searchResult.Results.Select((passage, index) => $"[Passage {index + 1}]\n{passage.Content}"));
        var priorTurns = conversation is null
            ? "(none)"
            : string.Join(
                "\n",
                conversation.Messages
                    .OrderBy(message => message.CreatedAtUtc)
                    .TakeLast(6)
                    .Select(message => message.Role.ToLowerInvariant() switch
                    {
                        "user" => $"Question: {message.Content}",
                        "assistant" => $"Answer: {message.Content}",
                        _ => null
                    })
                    .Where(turn => turn is not null));
        var promptTemplate = AgentPromptTemplates.ManualQuestionAnswerPrompt;
        var prompt = string.Format(promptTemplate.UserPromptTemplate, priorTurns, request.Question, evidence);
        var estimatedTokens = tokenEstimator.EstimateTokens(
            $"{promptTemplate.SystemPrompt}\n{prompt}");

        var reservation = await costGovernor.EstimateAndReserveAsync(
            userId,
            estimatedTokens,
            openAiOptions.Value.Model,
            cancellationToken);

        if (reservation.Status == CostGovernorStatus.Blocked)
        {
            return Results.Json(
                new BudgetRefusalDto(
                    "budget_exhausted",
                    reservation.RemainingBudget,
                    reservation.EstimatedCost,
                    ["Wait for budget reset", "Request budget increase", "Try cheaper model tier"]),
                statusCode: StatusCodes.Status402PaymentRequired);
        }

        if (reservation.Status == CostGovernorStatus.Cached || reservation.ReservationId is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "A grounded answer is unavailable.");
        }

        var reservationId = reservation.ReservationId.Value;
        var reservationSettled = false;

        Task<CompletionResult> CompleteAsync(int maxTokens) => modelProvider.CompleteAsync(
            new CompletionRequest(
                prompt,
                promptTemplate.SystemPrompt,
                Model: reservation.ModelName,
                Temperature: 0.2f,
                MaxTokens: maxTokens,
                ReservationId: reservationId.ToString()),
            cancellationToken);

        try
        {
            var answerTokenBudget = agenticOptions.Value.MaxAnswerTokens;
            CompletionResult completion;
            EquipFlow.Domain.Budget.ValueObjects.TokenUsage usage;
            try
            {
                completion = await CompleteAsync(answerTokenBudget);
                usage = EquipFlow.Domain.Budget.ValueObjects.TokenUsage.FromActual(
                    completion.Usage.InputTokens,
                    completion.Usage.OutputTokens);

                if (WasCutByTokenLimit(completion))
                {
                    // A cut answer still looks like an answer, minus its Sources line. Retrying once
                    // with double the budget is cheaper than handing back half a procedure, and the
                    // first call's tokens are added to the usage so the budget still accounts for
                    // both attempts.
                    loggerFactory.CreateLogger(nameof(ChatEndpoints)).LogWarning(
                        "Answer for user {UserId} was cut at {Tokens} tokens; retrying with {RetryTokens}.",
                        userId,
                        answerTokenBudget,
                        answerTokenBudget * 2);

                    var retried = await CompleteAsync(answerTokenBudget * 2);
                    usage = EquipFlow.Domain.Budget.ValueObjects.TokenUsage.FromActual(
                        completion.Usage.InputTokens + retried.Usage.InputTokens,
                        completion.Usage.OutputTokens + retried.Usage.OutputTokens);
                    completion = retried;
                }
            }
            catch (InvalidOperationException exception)
            {
                loggerFactory.CreateLogger(nameof(ChatEndpoints))
                    .LogWarning(exception, "Chat completion failed for user {UserId}.", userId);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "A grounded answer is unavailable.");
            }

            if (string.Equals(completion.ProviderName, "Mock", StringComparison.OrdinalIgnoreCase))
            {
                loggerFactory.CreateLogger(nameof(ChatEndpoints))
                    .LogWarning("Refusing mock completion for user {UserId}.", userId);
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "A grounded answer is unavailable.");
            }

            var actualUsage = usage;
            var modelUsed = string.IsNullOrWhiteSpace(completion.ModelIdentifier)
                || completion.ModelIdentifier == "unknown"
                    ? reservation.ModelName ?? openAiOptions.Value.Model
                    : completion.ModelIdentifier;
            var reconciled = await costGovernor.ReconcileAsync(
                userId,
                reservationId.ToString(),
                actualUsage,
                modelUsed,
                reservationId.ToString(),
                agentRunId: null,
                cancellationToken: cancellationToken);
            if (!reconciled)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "The model usage could not be reconciled.");
            }
            reservationSettled = true;

            var (answer, citations, isRefusal, refusalReason) = ParseAnswer(
                completion.Text,
                searchResult);

            // The summary sits above the quote and never replaces it. A refusal has nothing to
            // summarise, and a summary that cannot be written is simply absent.
            var summary = isRefusal
                ? null
                : await summaryWriter.SummariseAsync(
                    userId,
                    request.Question,
                    searchResult.Results[0].Content,
                    cancellationToken);
            // The evaluation harness and any other machine caller answers through this route. It
            // sets PersistConversation to false: a run of the golden set must not leave a hundred
            // questions in the history of the account it ran under.
            var conversationId = request.ConversationId ?? Guid.Empty;
            if (request.PersistConversation)
            {
                conversationId = request.ConversationId
                    ?? await sender.Send(
                        new StartConversationCommand(
                            userId,
                            ConversationTitle.From(request.Question)),
                        cancellationToken);
                var metadata = JsonSerializer.Serialize(
                    new { citations, isRefusal, refusalReason },
                    JsonSerializerOptions.Web);
                try
                {
                    await sender.Send(
                        new AppendConversationMessageCommand(
                            conversationId,
                            userId,
                            "user",
                            request.Question),
                        cancellationToken);
                    await sender.Send(
                        new AppendConversationMessageCommand(
                            conversationId,
                            userId,
                            "assistant",
                            answer,
                            metadata),
                        cancellationToken);
                }
                catch (InvalidOperationException)
                {
                    return Results.NotFound();
                }
            }

            return Results.Ok(new ChatAskResponse(
                conversationId,
                answer,
                citations,
                isRefusal,
                refusalReason,
                summary));
        }
        finally
        {
            if (!reservationSettled)
            {
                await costGovernor.ReleaseAsync(userId, reservationId, cancellationToken);
            }
        }
    }

    private static bool WasCutByTokenLimit(CompletionResult completion) =>
        completion.FinishReason is not null
        && completion.FinishReason.Contains("length", StringComparison.OrdinalIgnoreCase);

    private static bool HasPassages(SearchDocumentsQueryResult result) =>
        !result.IsRefusal && result.Results.Count > 0;

    private static (string Answer, ChatAskCitation[] Citations, bool IsRefusal, string? RefusalReason) ParseAnswer(
        string answer,
        SearchDocumentsQueryResult searchResult)
    {
        var lines = answer.Split('\n');
        var sourcesLineIndex = Array.FindLastIndex(lines, line => !string.IsNullOrWhiteSpace(line));
        if (sourcesLineIndex < 0)
        {
            return (answer, [], false, null);
        }

        var sourcesLine = lines[sourcesLineIndex].TrimEnd('\r');
        const string sourcesPrefix = "Sources:";
        if (!sourcesLine.StartsWith(sourcesPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return (answer, [], false, null);
        }

        var lineStart = lines
            .Take(sourcesLineIndex)
            .Sum(line => line.Length + 1);
        var answerWithoutSources = answer[..lineStart].TrimEnd('\r', '\n');

        // Models write "none", "None.", "none,", "*none*" and "none of the passages".
        // Treat it as a refusal only when the list carries no passage number at all and
        // starts with the word none, so a numbered list can never be mistaken for one.
        var sourceList = sourcesLine[sourcesPrefix.Length..]
            .Trim()
            .Trim('*', '_', '`', '"', '\'');

        const string refusalReason = "The retrieved passages do not contain an answer to this question.";
        if (Regex.IsMatch(sourceList, @"\d") is false
            && sourceList.StartsWith("none", StringComparison.OrdinalIgnoreCase))
        {
            return (answerWithoutSources, [], true, refusalReason);
        }

        var citations = new List<ChatAskCitation>(3);
        var seenCitations = new HashSet<(string DocumentTitle, string? Section, int? Page)>();
        foreach (Match match in Regex.Matches(sourceList, @"-?\d+"))
        {
            if (!int.TryParse(match.Value, out var passageNumber)
                || passageNumber < 1
                || passageNumber > searchResult.Results.Count)
            {
                continue;
            }

            var citation = searchResult.Results[passageNumber - 1].Citation;
            var key = (citation.DocumentTitle, citation.Section, citation.Page);
            if (seenCitations.Add(key))
            {
                citations.Add(new ChatAskCitation(
                    citation.DocumentTitle,
                    citation.Section,
                    citation.Page));
                if (citations.Count == 3)
                {
                    break;
                }
            }
        }

        return (answerWithoutSources, citations.ToArray(), false, null);
    }
}

/// <summary>
/// A question for the grounded-answer route. <paramref name="PersistConversation"/> is false only
/// for machine callers such as the evaluation harness, which must not write into a person's history.
/// </summary>
public sealed record ChatAskRequest(
    string Question,
    Guid? ConversationId = null,
    bool PersistConversation = true);

public sealed record ChatAskResponse(
    Guid ConversationId,
    string Answer,
    IReadOnlyList<ChatAskCitation> Citations,
    bool IsRefusal = false,
    string? RefusalReason = null,
    string? Summary = null);

public sealed record ChatAskCitation(string DocumentTitle, string? Section, int? Page);
