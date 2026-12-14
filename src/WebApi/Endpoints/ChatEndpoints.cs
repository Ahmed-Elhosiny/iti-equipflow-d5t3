using System.Security.Claims;
using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Conversations.Queries;
using EquipFlow.Application.Conversations.Queries.Dtos;
using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Prompts;
using EquipFlow.Application.Search.Queries;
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
                "Manager"))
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
        IOptions<OpenAIOptions> openAiOptions,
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

        var searchResult = await sender.Send(
            new SearchDocumentsQuery(request.Question),
            cancellationToken);

        if (HasPassages(searchResult) is false)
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

        if (HasPassages(searchResult) is false)
        {
            return Results.Ok(searchResult.IsRefusal
                ? searchResult
                : SearchDocumentsQueryResult.Refused(
                    "No sufficiently relevant documents found for the given query."));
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
        try
        {
            var conversationId = request.ConversationId
                ?? await sender.Send(
                    new StartConversationCommand(
                        userId,
                        request.Question[..Math.Min(50, request.Question.Length)]),
                    cancellationToken);

            try
            {
                await sender.Send(
                    new AppendConversationMessageCommand(
                        conversationId,
                        userId,
                        "user",
                        request.Question),
                    cancellationToken);
            }
            catch (InvalidOperationException)
            {
                return Results.NotFound();
            }

            var completion = await modelProvider.CompleteAsync(
                new CompletionRequest(
                    prompt,
                    promptTemplate.SystemPrompt,
                    Model: reservation.ModelName,
                    Temperature: 0.2f),
                cancellationToken);

            var actualUsage = EquipFlow.Domain.Budget.ValueObjects.TokenUsage.FromActual(
                completion.Usage.InputTokens,
                completion.Usage.OutputTokens);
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
                cancellationToken);
            if (!reconciled)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "The model usage could not be reconciled.");
            }
            reservationSettled = true;

            var citations = searchResult.Results
                .Select(result => new ChatAskCitation(
                    result.Citation.DocumentTitle,
                    result.Citation.Section,
                    result.Citation.Page))
                .ToArray();
            var metadata = JsonSerializer.Serialize(
                new { citations },
                JsonSerializerOptions.Web);
            await sender.Send(
                new AppendConversationMessageCommand(
                    conversationId,
                    userId,
                    "assistant",
                    completion.Text,
                    metadata),
                cancellationToken);

            return Results.Ok(new ChatAskResponse(conversationId, completion.Text, citations));
        }
        finally
        {
            if (!reservationSettled)
            {
                await costGovernor.ReleaseAsync(userId, reservationId, cancellationToken);
            }
        }
    }

    private static bool HasPassages(SearchDocumentsQueryResult result) =>
        !result.IsRefusal && result.Results.Count > 0;
}

public sealed record ChatAskRequest(string Question, Guid? ConversationId = null);

public sealed record ChatAskResponse(
    Guid ConversationId,
    string Answer,
    IReadOnlyList<ChatAskCitation> Citations);

public sealed record ChatAskCitation(string DocumentTitle, string? Section, int? Page);