using EquipFlow.Application.Options;
using EquipFlow.Application.Ports.LLM;
using EquipFlow.Domain.Budget.ValueObjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Runtime.CompilerServices;
using ApplicationChatMessage = EquipFlow.Application.Ports.LLM.ChatMessage;
using ApplicationToolCall = EquipFlow.Application.Ports.LLM.ToolCall;

namespace EquipFlow.Infrastructure.LLM;

/// <summary>
/// Generates completions using the OpenAI Chat Completions API.
/// </summary>
public sealed class OpenAILLMGenerationAdapter : ILLMGenerationPort
{
    private readonly OpenAIClient _client;
    private readonly IOptions<OpenAIOptions> _options;
    private readonly ILogger<OpenAILLMGenerationAdapter> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenAILLMGenerationAdapter"/> class.
    /// </summary>
    /// <param name="options">The OpenAI configuration.</param>
    /// <param name="logger">The logger used to record generation failures.</param>
    public OpenAILLMGenerationAdapter(
        IOptions<OpenAIOptions> options,
        IOptions<LlmOptions> llmOptions,
        ILogger<OpenAILLMGenerationAdapter> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(llmOptions);
        ArgumentNullException.ThrowIfNull(logger);

         if (string.IsNullOrWhiteSpace(options.Value.ApiKey))
        {
            throw new ArgumentException("OpenAI API key is required.", nameof(options));
        }

        var clientOptions = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(options.Value.Endpoint))
        {
            clientOptions.Endpoint = new Uri(options.Value.Endpoint);
        }

        // The per-attempt deadline is configuration (Llm:RequestTimeoutSeconds), not a constant:
        // a provider that hangs has to give up in time for the next provider in the chain to
        // answer. The client's own timeout is set from the same key so the SDK does not sit on a
        // dead socket after the chain has already moved on.
        clientOptions.NetworkTimeout = TimeSpan.FromSeconds(Math.Max(1, llmOptions.Value.RequestTimeoutSeconds));
        clientOptions.RetryPolicy = new ClientRetryPolicy(0);

        var credential = new ApiKeyCredential(options.Value.ApiKey);
        _client = new OpenAIClient(credential, clientOptions);
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<LLMResult> CompleteAsync(
        LLMRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ReservationId))
        {
            throw new InvalidOperationException("ADR-004 Violation: LLM generation requires a valid Budget ReservationId.");
        }

        var model = ResolveModel(request);


        try
        {
            var messages = request.Messages.Select(MapMessage).ToList();
            var completionOptions = new ChatCompletionOptions
            {
                Temperature = (float)request.Temperature,
                MaxOutputTokenCount = request.MaxTokens
            };
            // FIX: Only set MaxOutputTokenCount if it has a valid positive value
            if (request.MaxTokens.HasValue && request.MaxTokens.Value > 0)
            {
                completionOptions.MaxOutputTokenCount = request.MaxTokens.Value;
            }

            if (request.Tools is { Count: > 0 })
            {
                foreach (var tool in request.Tools)
                {
                    completionOptions.Tools.Add(
                        ChatTool.CreateFunctionTool(
                            tool.Name,
                            tool.Description,
                            BinaryData.FromString(tool.ParametersJsonSchema)));
                }
            }

            var completion = await _client
                .GetChatClient(model)
                .CompleteChatAsync(messages, completionOptions, cancellationToken);

            var response = completion.Value;
            var content = string.Join(string.Empty, response.Content.Select(part => part.Text));
            IReadOnlyList<ApplicationToolCall>? toolCalls = response.ToolCalls is { Count: > 0 }
                ? response.ToolCalls
                    .Select(toolCall => new ApplicationToolCall(
                        toolCall.Id,
                        toolCall.FunctionName,
                        toolCall.FunctionArguments.ToString()))
                    .ToList()
                : null;

                        var promptTokens = response.Usage?.InputTokenCount ?? 0;
            var completionTokens = response.Usage?.OutputTokenCount ?? 0;

            // Calculate genuine cost using the injected ModelPricing dictionary
            var pricing = _options.Value.ModelPricing.GetValueOrDefault(
                model,
                (_options.Value.PromptTokenPricePer1K, _options.Value.CompletionTokenPricePer1K));

            var costUsd = (promptTokens / 1000m * pricing.Item1) + (completionTokens / 1000m * pricing.Item2);

            return new LLMResult(
                content,
                toolCalls,
                response.FinishReason.ToString(),
                promptTokens,
                completionTokens,
                response.Usage is null
                    ? null
                    : TokenUsage.FromActual(promptTokens, completionTokens),
                "OpenAI",
                model,
                costUsd);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "OpenAI chat completion failed.");
            throw;
        }
    }

    /// <summary>
    /// The model this call runs on: the one the request names, or the configured one when it names
    /// none. Before this, the configured model was used no matter what the caller asked for, so a
    /// routing decision could never change which model answered.
    /// </summary>
    private string ResolveModel(LLMRequest request) =>
        string.IsNullOrWhiteSpace(request.Model) ? _options.Value.Model : request.Model;

    /// <inheritdoc />
    public async IAsyncEnumerable<LLMStreamChunk> StreamAsync(
        LLMRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
         if (string.IsNullOrWhiteSpace(request.ReservationId))
        {
            throw new InvalidOperationException("ADR-004 Violation: LLM generation requires a valid Budget ReservationId.");
        }

        var model = ResolveModel(request);

        IAsyncEnumerator<StreamingChatCompletionUpdate> updates;
        try
        {
            var messages = request.Messages.Select(MapMessage).ToList();
            var completionOptions = new ChatCompletionOptions
            {
                Temperature = (float)request.Temperature,
                MaxOutputTokenCount = request.MaxTokens
            };
            // FIX: Only set MaxOutputTokenCount if it has a valid positive value
            if (request.MaxTokens.HasValue && request.MaxTokens.Value > 0)
            {
                completionOptions.MaxOutputTokenCount = request.MaxTokens.Value;
            }

            updates = _client
                .GetChatClient(model)
                .CompleteChatStreamingAsync(messages, completionOptions, cancellationToken)
                .GetAsyncEnumerator(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "OpenAI chat completion streaming failed.");
            throw;
        }

        await using (updates)
        {
            while (true)
            {
                bool hasUpdate;
                try
                {
                    hasUpdate = await updates.MoveNextAsync();
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "OpenAI chat completion streaming failed.");
                    throw;
                }

                if (!hasUpdate)
                {
                    break;
                }

                var update = updates.Current;
                string? deltaContent;
                ChatFinishReason? finishReason;
                try
                {
                    deltaContent = string.Concat(update.ContentUpdate.Select(part => part.Text));
                    finishReason = update.FinishReason;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "OpenAI chat completion streaming failed.");
                    throw;
                }

                yield return new LLMStreamChunk(
                    string.IsNullOrEmpty(deltaContent) ? null : deltaContent,
                    null,
                    finishReason is not null,
                    finishReason?.ToString());
            }
        }
    }

    private static OpenAI.Chat.ChatMessage MapMessage(ApplicationChatMessage message) => message.Role switch
    {
        ChatRole.System => new SystemChatMessage(message.Content),
        ChatRole.User => new UserChatMessage(message.Content),
        ChatRole.Assistant => new AssistantChatMessage(message.Content),
        ChatRole.Tool => new ToolChatMessage(message.ToolCallId ?? string.Empty, message.Content),
        _ => throw new ArgumentOutOfRangeException(nameof(message.Role), message.Role, "Unsupported chat message role.")
    };
}
