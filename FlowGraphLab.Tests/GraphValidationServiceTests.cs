using FlowGraphLab.Contracts;
using FlowGraphLab.Services;

namespace FlowGraphLab.Tests;

public sealed class GraphValidationServiceTests
{
    private readonly GraphValidationService _service = new();

    [Fact]
    public void Validate_Fails_WhenSourceAndSinkMatch()
    {
        var graph = CreateGraph(sourceNodeId: "s", sinkNodeId: "s");

        var result = _service.Validate(graph);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "source-sink.same");
    }

    [Fact]
    public void Validate_Fails_WhenCapacityIsInvalid()
    {
        var graph = CreateGraph(edges:
        [
            new FlowEdgeDto("e1", "s", "t", 0)
        ]);

        var result = _service.Validate(graph);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "edge.capacity.invalid");
    }

    [Fact]
    public void Validate_Fails_WhenEdgeReferencesMissingNode()
    {
        var graph = CreateGraph(edges:
        [
            new FlowEdgeDto("e1", "s", "missing", 4)
        ]);

        var result = _service.Validate(graph);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "edge.to.missing");
    }

    [Fact]
    public void Validate_Warns_WhenSinkIsDisconnected()
    {
        var graph = CreateGraph(edges:
        [
            new FlowEdgeDto("e1", "s", "a", 4)
        ]);

        var result = _service.Validate(graph);

        Assert.True(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "sink.unreachable");
    }

    [Fact]
    public void Validate_Fails_WhenNodeIdsDuplicate()
    {
        var graph = new FlowGraphDto(
            [
                new FlowNodeDto("s", "S", new NodePositionDto(0, 0)),
                new FlowNodeDto("s", "Duplicate", new NodePositionDto(1, 1)),
                new FlowNodeDto("t", "T", new NodePositionDto(2, 2))
            ],
            [
                new FlowEdgeDto("e1", "s", "t", 3)
            ],
            "s",
            "t");

        var result = _service.Validate(graph);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == "node.id.duplicate");
    }

    private static FlowGraphDto CreateGraph(IReadOnlyList<FlowEdgeDto>? edges = null, string sourceNodeId = "s", string sinkNodeId = "t")
    {
        return new FlowGraphDto(
            [
                new FlowNodeDto("s", "S", new NodePositionDto(0, 0)),
                new FlowNodeDto("a", "A", new NodePositionDto(1, 1)),
                new FlowNodeDto("t", "T", new NodePositionDto(2, 2))
            ],
            edges ?? [new FlowEdgeDto("e1", "s", "t", 3)],
            sourceNodeId,
            sinkNodeId);
    }
}
