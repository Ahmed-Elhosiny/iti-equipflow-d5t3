using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.CostGovernor.Queries.Dtos;
using MediatR;

namespace EquipFlow.Application.CostGovernor.Queries;

/// <summary>
/// Handles the retrieval of run spend history for a specific user.
/// </summary>
public sealed class GetMySpendQueryHandler(IRunSpendRepository runSpendRepository)
    : IRequestHandler<GetMySpendQuery, IEnumerable<RunHistoryDto>>
{
    public async Task<IEnumerable<RunHistoryDto>> Handle(
        GetMySpendQuery request,
        CancellationToken cancellationToken)
    {
        var spends = await runSpendRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        
        // A RunSpend row is only written when a reservation is reconciled or committed, so every
        // row here is a finished run. The status used to read "Reserved" whenever the actual cost
        // was zero, which made a settled run that cost nothing look like one still in flight. What
        // the row can honestly say is whether it was charged or not.
        return spends.Select(spend => new RunHistoryDto(
            RunId: spend.RunId,
            Timestamp: spend.CreatedAtUtc.UtcDateTime,
            // The column this fills is the model, not an agent: the field keeps its old name, but
            // what travels in it is spend.ModelUsed.
            AgentName: spend.ModelUsed,
            EstimatedCost: spend.ReservedAmount.Amount,
            ActualCost: spend.ActualAmount.Amount,
            Status: spend.ActualAmount.Amount > 0 ? "Charged" : "No charge",
            AgentRunId: spend.AgentRunId
        )).OrderByDescending(dto => dto.Timestamp).ToList();
    }
}
