using FlowGraphLab.Contracts;

namespace FlowGraphLab.Services;

public sealed class GraphValidationService : IGraphValidationService
{
    public FlowValidationResultDto Validate(FlowGraphDto graph)
    {
        var issues = new List<ValidationIssueDto>();

        if (graph.Nodes.Count == 0)
        {
            issues.Add(new ValidationIssueDto("graph.empty", "Add at least one node to build a flow network.", ValidationSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(graph.SourceNodeId))
        {
            issues.Add(new ValidationIssueDto("source.missing", "Select a source node.", ValidationSeverity.Error));
        }

        if (string.IsNullOrWhiteSpace(graph.SinkNodeId))
        {
            issues.Add(new ValidationIssueDto("sink.missing", "Select a sink node.", ValidationSeverity.Error));
        }

        if (!string.IsNullOrWhiteSpace(graph.SourceNodeId) &&
            graph.SourceNodeId == graph.SinkNodeId)
        {
            issues.Add(new ValidationIssueDto("source-sink.same", "Source and sink must be different nodes.", ValidationSeverity.Error, graph.SourceNodeId));
        }

        var nodeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in graph.Nodes)
        {
            if (string.IsNullOrWhiteSpace(node.Id))
            {
                issues.Add(new ValidationIssueDto("node.id.missing", "Every node needs a stable id.", ValidationSeverity.Error));
                continue;
            }

            if (!nodeIds.Add(node.Id))
            {
                issues.Add(new ValidationIssueDto("node.id.duplicate", $"Duplicate node id '{node.Id}'.", ValidationSeverity.Error, node.Id));
            }
        }

        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in graph.Edges)
        {
            if (string.IsNullOrWhiteSpace(edge.Id))
            {
                issues.Add(new ValidationIssueDto("edge.id.missing", "Every edge needs a stable id.", ValidationSeverity.Error));
                continue;
            }

            if (!edgeIds.Add(edge.Id))
            {
                issues.Add(new ValidationIssueDto("edge.id.duplicate", $"Duplicate edge id '{edge.Id}'.", ValidationSeverity.Error, edge.Id));
            }

            if (edge.Capacity <= 0)
            {
                issues.Add(new ValidationIssueDto("edge.capacity.invalid", "Edge capacities must be positive integers.", ValidationSeverity.Error, edge.Id));
            }

            if (edge.FromNodeId == edge.ToNodeId)
            {
                issues.Add(new ValidationIssueDto("edge.self-loop", "Self-loops are not supported in version 1.", ValidationSeverity.Error, edge.Id));
            }

            if (!nodeIds.Contains(edge.FromNodeId))
            {
                issues.Add(new ValidationIssueDto("edge.from.missing", $"Edge '{edge.Id}' points to a missing source node '{edge.FromNodeId}'.", ValidationSeverity.Error, edge.Id));
            }

            if (!nodeIds.Contains(edge.ToNodeId))
            {
                issues.Add(new ValidationIssueDto("edge.to.missing", $"Edge '{edge.Id}' points to a missing target node '{edge.ToNodeId}'.", ValidationSeverity.Error, edge.Id));
            }
        }

        if (!string.IsNullOrWhiteSpace(graph.SourceNodeId) && !nodeIds.Contains(graph.SourceNodeId))
        {
            issues.Add(new ValidationIssueDto("source.invalid", $"Selected source '{graph.SourceNodeId}' is not present in the graph.", ValidationSeverity.Error, graph.SourceNodeId));
        }

        if (!string.IsNullOrWhiteSpace(graph.SinkNodeId) && !nodeIds.Contains(graph.SinkNodeId))
        {
            issues.Add(new ValidationIssueDto("sink.invalid", $"Selected sink '{graph.SinkNodeId}' is not present in the graph.", ValidationSeverity.Error, graph.SinkNodeId));
        }

        if (issues.Any(issue => issue.Severity == ValidationSeverity.Error))
        {
            return new FlowValidationResultDto(issues);
        }

        if (!string.IsNullOrWhiteSpace(graph.SourceNodeId) &&
            !string.IsNullOrWhiteSpace(graph.SinkNodeId) &&
            !IsSinkReachable(graph, graph.SourceNodeId, graph.SinkNodeId))
        {
            issues.Add(new ValidationIssueDto("sink.unreachable", "The sink is not reachable from the source in the current directed graph.", ValidationSeverity.Warning, graph.SinkNodeId));
        }

        return new FlowValidationResultDto(issues);
    }

    private static bool IsSinkReachable(FlowGraphDto graph, string sourceNodeId, string sinkNodeId)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { sourceNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(sourceNodeId);

        while (queue.Count > 0)
        {
            var nodeId = queue.Dequeue();
            if (nodeId == sinkNodeId)
            {
                return true;
            }

            foreach (var edge in graph.Edges.Where(edge => edge.FromNodeId == nodeId))
            {
                if (visited.Add(edge.ToNodeId))
                {
                    queue.Enqueue(edge.ToNodeId);
                }
            }
        }

        return false;
    }
}
