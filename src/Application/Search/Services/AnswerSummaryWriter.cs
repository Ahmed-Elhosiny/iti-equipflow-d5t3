using System.Text.RegularExpressions;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Writes the short summary that sits above a quoted passage on the answer screen.
/// </summary>
/// <remarks>
/// The answer screen quotes the passage that answers the question, and a ten-step procedure buries
/// the figure that was asked for in step eight. The summary says what the passage says, in at most
/// two sentences, and nothing else.
///
/// It is additive and never a replacement: when it cannot be written, for any reason, the caller
/// still returns the quoted answer. Every failure below returns null rather than an error.
///
/// The numeric guard is the part that makes the claim checkable. A prompt can ask the model not to
/// invent a figure; only a check can stop one reaching the screen. Every number in the summary has
/// to appear in the passage, or the summary is thrown away whole. It is never repaired, because a
/// repaired summary is a summary nobody can trust.
/// </remarks>
public sealed partial class AnswerSummaryWriter(
    ICostGovernor costGovernor,
    ILLMProvider modelProvider,
    ITokenEstimator tokenEstimator,
    IOptions<OpenAIOptions> openAiOptions,
    ILogger<AnswerSummaryWriter>? logger = null)
{
    /// <summary>The most sentences a summary may run to.</summary>
    public const int MaxSentences = 2;

    /// <summary>How many tokens the summary call may spend.</summary>
    public const int MaxSummaryTokens = 180;

    /// <summary>
    /// The instruction the summary call runs under. Public so a test can tell a summary call from
    /// an answer call without guessing at the prompt.
    /// </summary>
    public const string SystemPrompt =
        "You summarise one quoted passage from a plant manual for an engineer. " +
        "Use only what the passage says. Write at most two sentences. " +
        "Do not add a number that is not written in the passage. " +
        "Do not greet, do not explain, and do not mention the passage itself.";

    /// <summary>
    /// Writes a summary of <paramref name="passage"/> for <paramref name="question"/>, or returns
    /// null when it cannot be written or does not pass the numeric guard.
    /// </summary>
    public async Task<string?> SummariseAsync(
        string userId,
        string question,
        string passage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)
            || string.IsNullOrWhiteSpace(question)
            || string.IsNullOrWhiteSpace(passage))
        {
            return null;
        }

        var prompt = BuildPrompt(question, passage);

        CostGovernorResult reservation;
        try
        {
            reservation = await costGovernor.EstimateAndReserveAsync(
                userId,
                tokenEstimator.EstimateTokens(prompt),
                openAiOptions.Value.Model,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger?.LogWarning(exception, "The budget could not be checked for a summary; returning the answer without one.");
            return null;
        }

        // A refused or cached reservation means no summary: a summary that cannot be afforded must
        // never cost the reader the answer underneath it.
        if (reservation.Status != CostGovernorStatus.Reserved || reservation.ReservationId is null)
        {
            return null;
        }

        var reservationId = reservation.ReservationId.Value;
        CompletionResult completion;
        try
        {
            completion = await modelProvider.CompleteAsync(
                new CompletionRequest(
                    prompt,
                    SystemPrompt,
                    Model: reservation.ModelName,
                    Temperature: 0.1f,
                    MaxTokens: MaxSummaryTokens,
                    ReservationId: reservationId.ToString()),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger?.LogWarning(exception, "The summary call failed; returning the answer without one.");
            await ReleaseQuietlyAsync(userId, reservationId, cancellationToken);
            return null;
        }

        try
        {
            await costGovernor.ReconcileAsync(
                userId,
                reservationId.ToString(),
                EquipFlow.Domain.Budget.ValueObjects.TokenUsage.FromActual(completion.Usage.InputTokens, completion.Usage.OutputTokens),
                string.IsNullOrWhiteSpace(completion.ModelIdentifier) || completion.ModelIdentifier == "unknown"
                    ? reservation.ModelName ?? openAiOptions.Value.Model
                    : completion.ModelIdentifier,
                cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The answer is already written; a failed reconciliation must not take it away.
            logger?.LogWarning(exception, "The summary's usage could not be reconciled.");
        }

        if (string.Equals(completion.ProviderName, "Mock", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var summary = FirstSentences(completion.Text, MaxSentences);
        if (string.IsNullOrWhiteSpace(summary))
        {
            return null;
        }

        if (!NumbersAppearInPassage(summary, passage))
        {
            logger?.LogWarning("A summary was discarded because it carried a number the passage does not.");
            return null;
        }

        return summary;
    }

    /// <summary>
    /// Whether every number in <paramref name="summary"/> is written in <paramref name="passage"/>.
    /// </summary>
    /// <remarks>
    /// The digits are compared, not the separators: "1,200" and "1200" are the same figure, and a
    /// comma decimal written "0,5" is the same as "0.5". Everything else has to match exactly, so a
    /// summary that turns a 32.0 mm torque into 35.0 is thrown away.
    /// </remarks>
    public static bool NumbersAppearInPassage(string summary, string passage)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return false;
        }

        var written = NumbersIn(passage);
        foreach (var number in NumbersIn(summary))
        {
            if (!written.Contains(number))
            {
                return false;
            }
        }

        return true;
    }

    private static HashSet<string> NumbersIn(string text)
    {
        var numbers = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in NumberPattern().Matches(text))
        {
            var digits = match.Value.Replace(",", string.Empty).Replace(".", string.Empty);
            if (digits.Length > 0)
            {
                numbers.Add(digits);
            }
        }

        return numbers;
    }

    /// <summary>Keeps the first <paramref name="count"/> sentences and drops the rest.</summary>
    private static string FirstSentences(string text, int count)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        var sentences = SentenceBoundary().Split(trimmed);
        var kept = sentences
            .Where(sentence => !string.IsNullOrWhiteSpace(sentence))
            .Take(count)
            .Select(sentence => sentence.Trim());

        return string.Join(" ", kept);
    }

    private static string BuildPrompt(string question, string passage) =>
        $"Question: {question.Trim()}\n\nPassage:\n{passage.Trim()}\n\nSummary:";

    private async Task ReleaseQuietlyAsync(string userId, Guid reservationId, CancellationToken cancellationToken)
    {
        try
        {
            await costGovernor.ReleaseAsync(userId, reservationId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger?.LogWarning(exception, "A summary reservation could not be released.");
        }
    }

    /// <summary>A number as it is written: digits, with thousands and decimal separators inside.</summary>
    [GeneratedRegex(@"\d[\d.,]*\d|\d", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

    /// <summary>A sentence boundary: end punctuation followed by whitespace or the end of the text.</summary>
    [GeneratedRegex(@"(?<=[.!?])\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceBoundary();
}
