using FlowGraphLab.Contracts;

namespace FlowGraphLab.Services;

public sealed class EdmondsKarpFlowAnalysisService : IFlowAnalysisService
{
    public MaxFlowRunResultDto Run(FlowGraphDto graph)
    {
        if (string.IsNullOrWhiteSpace(graph.SourceNodeId) || string.IsNullOrWhiteSpace(graph.SinkNodeId))
        {
            throw new InvalidOperationException("Source and sink must be selected before running max flow.");
        }

        var adjacency = BuildResidualGraph(graph);
        var steps = new List<AugmentingPathStepDto>();
        var maxFlow = 0;
        var stepNumber = 1;

        while (TryFindAugmentingPath(graph.SourceNodeId, graph.SinkNodeId, adjacency, out var path))
        {
            var bottleneck = path.Min(edge => edge.ResidualCapacity);

            foreach (var edge in path)
            {
                edge.Flow += bottleneck;
                edge.Reverse!.Flow -= bottleneck;
            }

            maxFlow += bottleneck;
            steps.Add(BuildStep(stepNumber++, path, bottleneck, adjacency, graph.Edges));
        }

        var reachable = ComputeReachableNodes(graph.SourceNodeId, adjacency);
        var allNodeIds = graph.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var sinkSide = allNodeIds.Where(nodeId => !reachable.Contains(nodeId)).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var sourceSide = reachable.OrderBy(id => id, StringComparer.Ordinal).ToArray();

        return new MaxFlowRunResultDto(
            maxFlow,
            steps,
            BuildEdgeFlows(graph.Edges, adjacency),
            sourceSide,
            sinkSide);
    }

    private static Dictionary<string, List<ResidualEdge>> BuildResidualGraph(FlowGraphDto graph)
    {
        var adjacency = graph.Nodes.ToDictionary(node => node.Id, _ => new List<ResidualEdge>(), StringComparer.Ordinal);

        foreach (var edge in graph.Edges)
        {
            var forward = new ResidualEdge(edge.Id, edge.FromNodeId, edge.ToNodeId, edge.Capacity, isReverse: false);
            var reverse = new ResidualEdge(edge.Id, edge.ToNodeId, edge.FromNodeId, 0, isReverse: true);
            forward.Reverse = reverse;
            reverse.Reverse = forward;
            adjacency[edge.FromNodeId].Add(forward);
            adjacency[edge.ToNodeId].Add(reverse);
        }

        return adjacency;
    }

    private static bool TryFindAugmentingPath(
        string sourceNodeId,
        string sinkNodeId,
        IReadOnlyDictionary<string, List<ResidualEdge>> adjacency,
        out List<ResidualEdge> path)
    {
        var parents = new Dictionary<string, ResidualEdge>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal) { sourceNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(sourceNodeId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var edge in adjacency[current])
            {
                if (edge.ResidualCapacity <= 0 || !visited.Add(edge.To))
                {
                    continue;
                }

                parents[edge.To] = edge;
                if (edge.To == sinkNodeId)
                {
                    path = ReconstructPath(sourceNodeId, sinkNodeId, parents);
                    return true;
                }

                queue.Enqueue(edge.To);
            }
        }

        path = [];
        return false;
    }

    private static List<ResidualEdge> ReconstructPath(
        string sourceNodeId,
        string sinkNodeId,
        IReadOnlyDictionary<string, ResidualEdge> parents)
    {
        var path = new List<ResidualEdge>();
        var current = sinkNodeId;

        while (!string.Equals(current, sourceNodeId, StringComparison.Ordinal))
        {
            var edge = parents[current];
            path.Add(edge);
            current = edge.From;
        }

        path.Reverse();
        return path;
    }

    private static AugmentingPathStepDto BuildStep(
        int stepNumber,
        IReadOnlyList<ResidualEdge> path,
        int bottleneck,
        IReadOnlyDictionary<string, List<ResidualEdge>> adjacency,
        IReadOnlyList<FlowEdgeDto> originalEdges)
    {
        var pathNodeIds = new List<string> { path[0].From };
        pathNodeIds.AddRange(path.Select(edge => edge.To));

        return new AugmentingPathStepDto(
            stepNumber,
            pathNodeIds,
            path.Select(edge => edge.Id).ToArray(),
            bottleneck,
            BuildEdgeFlows(originalEdges, adjacency),
            adjacency
                .SelectMany(pair => pair.Value)
                .Where(edge => edge.ResidualCapacity > 0)
                .Select(edge => new ResidualEdgeDto(edge.From, edge.To, edge.ResidualCapacity, edge.Id, edge.IsReverse))
                .ToArray());
    }

    private static IReadOnlyList<EdgeFlowDto> BuildEdgeFlows(
        IReadOnlyList<FlowEdgeDto> originalEdges,
        IReadOnlyDictionary<string, List<ResidualEdge>> adjacency)
    {
        var forwardLookup = adjacency
            .SelectMany(pair => pair.Value)
            .Where(edge => !edge.IsReverse)
            .ToDictionary(edge => edge.Id, edge => edge, StringComparer.Ordinal);

        return originalEdges
            .Select(edge =>
            {
                var residualEdge = forwardLookup[edge.Id];
                return new EdgeFlowDto(edge.Id, residualEdge.Flow, edge.Capacity, residualEdge.Flow == edge.Capacity);
            })
            .ToArray();
    }

    private static HashSet<string> ComputeReachableNodes(
        string sourceNodeId,
        IReadOnlyDictionary<string, List<ResidualEdge>> adjacency)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { sourceNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(sourceNodeId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var edge in adjacency[current].Where(edge => edge.ResidualCapacity > 0))
            {
                if (visited.Add(edge.To))
                {
                    queue.Enqueue(edge.To);
                }
            }
        }

        return visited;
    }

    private sealed class ResidualEdge(string id, string from, string to, int capacity, bool isReverse)
    {
        public string Id { get; } = id;
        public string From { get; } = from;
        public string To { get; } = to;
        public int Capacity { get; } = capacity;
        public bool IsReverse { get; } = isReverse;
        public int Flow { get; set; }
        public ResidualEdge? Reverse { get; set; }
        public int ResidualCapacity => Capacity - Flow;
    }
}
