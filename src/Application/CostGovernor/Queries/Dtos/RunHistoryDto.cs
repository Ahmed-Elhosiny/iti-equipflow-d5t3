namespace EquipFlow.Application.CostGovernor.Queries.Dtos;

public sealed record RunHistoryDto(
    Guid RunId,
    DateTime Timestamp,
    string AgentName,
    decimal EstimatedCost,
    decimal ActualCost,
    string Status,
    /// <summary>
    /// The agent run behind this spend, or null on rows written before the column existed.
    /// Null means "not recorded", and must never be shown as zero.
    /// </summary>
    Guid? AgentRunId = null);