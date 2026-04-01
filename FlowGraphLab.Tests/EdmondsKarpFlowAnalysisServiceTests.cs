using FlowGraphLab.Contracts;
using FlowGraphLab.Services;

namespace FlowGraphLab.Tests;

public sealed class EdmondsKarpFlowAnalysisServiceTests
{
    private readonly EdmondsKarpFlowAnalysisService _service = new();

    [Fact]
    public void Run_ComputesSinglePathFlow()
    {
        var result = _service.Run(CreateGraph(
            [
                new FlowEdgeDto("e1", "s", "t", 7)
            ]));

        Assert.Equal(7, result.MaxFlow);
        Assert.Single(result.Steps);
        Assert.Equal(7, result.Steps[0].Bottleneck);
    }

    [Fact]
    public void Run_ComputesMultipleAugmentingPaths()
    {
        var result = _service.Run(CreateGraph(
            [
                new FlowEdgeDto("e1", "s", "a", 3),
                new FlowEdgeDto("e2", "a", "t", 3),
                new FlowEdgeDto("e3", "s", "b", 2),
                new FlowEdgeDto("e4", "b", "t", 2)
            ],
            ["s", "a", "b", "t"]));

        Assert.Equal(5, result.MaxFlow);
        Assert.Equal(2, result.Steps.Count);
    }

    [Fact]
    public void Run_MatchesKnownTextbookExample()
    {
        var result = _service.Run(CreateGraph(
            [
                new FlowEdgeDto("e1", "s", "a", 10),
                new FlowEdgeDto("e2", "s", "c", 10),
                new FlowEdgeDto("e3", "a", "b", 4),
                new FlowEdgeDto("e4", "a", "c", 2),
                new FlowEdgeDto("e5", "c", "d", 9),
                new FlowEdgeDto("e6", "d", "b", 6),
                new FlowEdgeDto("e7", "b", "t", 10),
                new FlowEdgeDto("e8", "d", "t", 10)
            ],
            ["s", "a", "b", "c", "d", "t"]));

        Assert.Equal(13, result.MaxFlow);
        Assert.Contains(result.FinalFlows, flow => flow.EdgeId == "e1" && flow.Flow > 0);
    }

    [Fact]
    public void Run_ReturnsZeroWhenNoPathExists()
    {
        var result = _service.Run(CreateGraph(
            [
                new FlowEdgeDto("e1", "s", "a", 5)
            ]));

        Assert.Equal(0, result.MaxFlow);
        Assert.Empty(result.Steps);
    }

    private static FlowGraphDto CreateGraph(IReadOnlyList<FlowEdgeDto> edges, IReadOnlyList<string>? nodeIds = null)
    {
        var ids = nodeIds ?? ["s", "a", "t"];
        var nodes = ids
            .Select((id, index) => new FlowNodeDto(id, id.ToUpperInvariant(), new NodePositionDto(index * 10, index * 10)))
            .ToArray();

        return new FlowGraphDto(nodes, edges, "s", "t");
    }
}
