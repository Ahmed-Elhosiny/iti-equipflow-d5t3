using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using Microsoft.Extensions.Options;

namespace EquipFlow.Infrastructure.LLM;

public sealed class BudgetAwareModelRouter : IModelRouter
{
    private readonly OpenAIOptions _openAiOptions;

    public BudgetAwareModelRouter(IOptions<OpenAIOptions> openAiOptions)
    {
        _openAiOptions = openAiOptions.Value;
    }

    public Task<ModelRoute?> GetCheaperModelAsync(
        decimal currentPricePerThousandTokens, 
        CancellationToken cancellationToken = default)
    {
        // Cascade: expensive -> gpt-4o-mini. There is no free step below it.
        //
        // This used to end at a route named "Ollama" priced at zero, which was not a model that
        // answered: the name only ever reached the reservation and a log line, while the call still
        // went to the configured provider. A zero reservation always succeeds, because an available
        // amount of zero is never less than a cost of zero, so an exhausted allowance reserved
        // successfully and the run went ahead. The real cost then arrived at reconciliation, after
        // the answer had been produced, and was capped against a limit that had nothing left. The
        // refusal this product is built around could not fire. Saying "no cheaper route" is the
        // honest answer, and it lets the caller block.
        if (currentPricePerThousandTokens > 0.001m)
        {
            var miniPrice = _openAiOptions.ModelPricing.TryGetValue("gpt-4o-mini", out var pricing) 
                ? pricing.Prompt 
                : 0.00015m;
            return Task.FromResult<ModelRoute?>(new ModelRoute("gpt-4o-mini", miniPrice));
        }

        return Task.FromResult<ModelRoute?>(null);
    }
}