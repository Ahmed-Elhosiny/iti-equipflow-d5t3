using System.Text;
using EquipFlow.Application.Agentic.Contracts;

namespace EquipFlow.Application.Agentic.Services;

/// <summary>
/// Renders retrieved passages for an agent prompt: one numbered block per passage, carrying the
/// chunk id the output contracts ask the model to cite.
/// </summary>
public static class EvidencePromptRenderer
{
    public const string NoEvidence = "No evidence retrieved yet.";

    public static string Render(IReadOnlyList<EvidenceChunk>? evidence)
    {
        if (evidence is null || evidence.Count == 0)
        {
            return NoEvidence;
        }

        var builder = new StringBuilder();
        for (var index = 0; index < evidence.Count; index++)
        {
            var chunk = evidence[index];
            var section = string.IsNullOrWhiteSpace(chunk.Section) ? "General" : chunk.Section;

            builder.Append("[Passage ").Append(index + 1).Append("] id=").Append(chunk.ChunkId)
                .Append(" | ").Append(chunk.DocumentTitle).Append(" - ").Append(section);
            if (chunk.Page is > 0)
            {
                builder.Append(" (page ").Append(chunk.Page.Value).Append(')');
            }

            builder.Append('\n').Append(chunk.Content).Append("\n\n");
        }

        return builder.ToString().TrimEnd();
    }
}
