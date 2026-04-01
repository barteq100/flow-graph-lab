using System.Net;
using System.Net.Http.Json;
using FlowGraphLab.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FlowGraphLab.Tests;

public sealed class FlowApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FlowApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Validate_ReturnsStructuredWarnings()
    {
        var graph = new FlowGraphDto(
            [
                new FlowNodeDto("s", "S", new NodePositionDto(0, 0)),
                new FlowNodeDto("t", "T", new NodePositionDto(1, 1))
            ],
            [],
            "s",
            "t");

        var response = await _client.PostAsJsonAsync("/api/flow/validate", graph);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FlowValidationResultDto>();
        Assert.NotNull(result);
        Assert.Contains(result!.Issues, issue => issue.Code == "sink.unreachable");
    }

    [Fact]
    public async Task MaxFlow_ReturnsDeterministicSteps()
    {
        var graph = new FlowGraphDto(
            [
                new FlowNodeDto("s", "S", new NodePositionDto(0, 0)),
                new FlowNodeDto("a", "A", new NodePositionDto(1, 1)),
                new FlowNodeDto("t", "T", new NodePositionDto(2, 2))
            ],
            [
                new FlowEdgeDto("e1", "s", "a", 3),
                new FlowEdgeDto("e2", "a", "t", 3)
            ],
            "s",
            "t");

        var response = await _client.PostAsJsonAsync("/api/flow/max-flow", graph);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<MaxFlowRunResultDto>();
        Assert.NotNull(result);
        Assert.Equal(3, result!.MaxFlow);
        Assert.Single(result.Steps);
        Assert.Equal(new[] { "s", "a", "t" }, result.Steps[0].PathNodeIds);
    }

    [Fact]
    public async Task MaxFlow_ReturnsBadRequestForInvalidGraph()
    {
        var graph = new FlowGraphDto(
            [
                new FlowNodeDto("s", "S", new NodePositionDto(0, 0))
            ],
            [],
            "s",
            "s");

        var response = await _client.PostAsJsonAsync("/api/flow/max-flow", graph);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<FlowValidationResultDto>();
        Assert.NotNull(result);
        Assert.Contains(result!.Issues, issue => issue.Code == "source-sink.same");
    }
}
