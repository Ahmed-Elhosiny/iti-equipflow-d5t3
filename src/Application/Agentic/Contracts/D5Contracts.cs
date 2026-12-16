namespace EquipFlow.Application.Agentic.Contracts;

// Agent 1: Symptom Matcher
public record SymptomMatchInput(string SymptomDescription, string? EquipmentIdHint = null, string? ProductionLineId = null);
public record SymptomMatchOutput(
    string EquipmentId, 
    string ManualRevision, 
    IReadOnlyList<string> MatchedSymptoms, 
    string Reasoning,
    bool IsGrounded = true) // <--- ADDED for AG-007 / Refusal logic
{
    public IReadOnlyList<RankedFault> RankedFaults { get; init; } = [];
    public IReadOnlyList<EvidenceChunk> EvidenceChunks { get; init; } = [];
}
public record RankedFault(string FaultName, double ConfidenceScore, IReadOnlyList<Guid> EvidenceChunkIds)
{
	public string FaultCode => FaultName;
	public string Description => FaultName;
	public double Confidence => ConfidenceScore;
}
public record EvidenceChunk(
    Guid ChunkId, 
    string Content, 
    double Score,
    Guid DocumentId,
    string DocumentTitle,
    int? Page = null,
    string? Section = null);

// Agent 2: Diagnostic & Safety Planner
/// <summary>
/// What the planner plans from. <paramref name="Evidence"/> carries the passages the symptom matcher
/// retrieved, so every step can name the passage it came from instead of asking the model to
/// remember an identifier it was never shown.
/// </summary>
public record DiagnosticPlanInput(
    string EquipmentId,
    string ManualRevision,
    IReadOnlyList<string> Symptoms,
    IReadOnlyList<EvidenceChunk>? Evidence = null);
public record DiagnosticPlanOutput(IReadOnlyList<DiagnosticStep> Steps, IReadOnlyList<SafetyPrerequisite> SafetyPrerequisites, string Reasoning);
public record DiagnosticStep(string Description, string? EvidenceChunkId);
public record SafetyPrerequisite(string Description, bool IsMandatory);

// Agent 3: Work Order Generator
public record WorkOrderInput(string EquipmentId, DiagnosticPlanOutput DiagnosticPlan);
public record WorkOrderOutput(
	string Title,
	string Description,
	IReadOnlyList<string> RequiredParts,
	string Priority,
	Guid? WorkOrderId = null,
	string? Summary = null,
	decimal EstimatedCost = 0);
