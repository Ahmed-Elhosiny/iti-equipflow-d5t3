using EquipFlow.Application.Prompts;
using Xunit;

namespace EquipFlow.Application.Tests.Prompts;

public sealed class AgentPromptTemplatesTests
{
    [Fact]
    public void ManualQuestionAnswerPrompt_RequiresListingUsedPassages()
    {
        Assert.Equal(2, AgentPromptTemplates.ManualQuestionAnswerPrompt.Version);
        Assert.Contains(
            "After your answer, on its own final line, list the passages you actually used in exactly this form: Sources: 1, 3. Use only numbers that appear in the passages above. If the passages did not answer the question, write Sources: none. Put nothing after that line.",
            AgentPromptTemplates.ManualQuestionAnswerPrompt.SystemPrompt);
    }
}
