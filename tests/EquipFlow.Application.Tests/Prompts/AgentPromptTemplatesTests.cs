using EquipFlow.Application.Prompts;
using Xunit;

namespace EquipFlow.Application.Tests.Prompts;

public sealed class AgentPromptTemplatesTests
{
    [Fact]
    public void ManualQuestionAnswerPrompt_RequiresListingUsedPassages()
    {
        Assert.Equal(3, AgentPromptTemplates.ManualQuestionAnswerPrompt.Version);
        Assert.Contains(
            "After your answer, on its own final line, list the passages you actually used in exactly this form: Sources: 1, 3. Use only numbers that appear in the passages above. If the passages did not answer the question, write Sources: none. Put nothing after that line.",
            AgentPromptTemplates.ManualQuestionAnswerPrompt.SystemPrompt);
    }

    [Fact]
    public void ManualQuestionAnswerPrompt_LeadsWithTheStepsAndTheirNumbers()
    {
        // A 512-token budget used to cut the answer off inside the removal steps, because the model
        // spent the start of the answer restating the tools list. The prompt now spends it on the
        // steps and their numbers instead.
        var systemPrompt = AgentPromptTemplates.ManualQuestionAnswerPrompt.SystemPrompt;

        Assert.Contains("Lead with what the technician has to do", systemPrompt);
        Assert.Contains("Do not list tools, parts or protective equipment unless", systemPrompt);
        Assert.Contains("eight short lines or fewer", systemPrompt);
        Assert.Contains("say that the provided passages do not contain the answer", systemPrompt);
    }
}
