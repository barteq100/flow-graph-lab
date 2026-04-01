namespace FlowGraphLab.Contracts;

public sealed record FlowGraphDto(
    IReadOnlyList<FlowNodeDto> Nodes,
    IReadOnlyList<FlowEdgeDto> Edges,
    string? SourceNodeId,
    string? SinkNodeId);

public sealed record FlowNodeDto(
    string Id,
    string Label,
    NodePositionDto Position,
    string Kind = "normal");

public sealed record FlowEdgeDto(
    string Id,
    string FromNodeId,
    string ToNodeId,
    int Capacity);

public sealed record NodePositionDto(
    double X,
    double Y);

public sealed record GraphSelectionDto(
    string? NodeId,
    string? EdgeId);

public sealed record GraphEditorChangeDto(
    FlowGraphDto Graph,
    GraphSelectionDto Selection);

public sealed record FlowValidationResultDto(
    IReadOnlyList<ValidationIssueDto> Issues)
{
    public bool IsValid => Issues.All(issue => issue.Severity != ValidationSeverity.Error);
}

public sealed record ValidationIssueDto(
    string Code,
    string Message,
    ValidationSeverity Severity,
    string? EntityId = null);

public sealed record MaxFlowRunResultDto(
    int MaxFlow,
    IReadOnlyList<AugmentingPathStepDto> Steps,
    IReadOnlyList<EdgeFlowDto> FinalFlows,
    IReadOnlyList<string> SourceSideNodeIds,
    IReadOnlyList<string> SinkSideNodeIds);

public sealed record AugmentingPathStepDto(
    int StepNumber,
    IReadOnlyList<string> PathNodeIds,
    IReadOnlyList<string> PathEdgeIds,
    int Bottleneck,
    IReadOnlyList<EdgeFlowDto> EdgeFlows,
    IReadOnlyList<ResidualEdgeDto> ResidualEdges);

public sealed record EdgeFlowDto(
    string EdgeId,
    int Flow,
    int Capacity,
    bool IsSaturated);

public sealed record ResidualEdgeDto(
    string FromNodeId,
    string ToNodeId,
    int ResidualCapacity,
    string BackingEdgeId,
    bool IsReverseEdge);

public enum ValidationSeverity
{
    Warning = 0,
    Error = 1
}
