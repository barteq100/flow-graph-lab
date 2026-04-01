using FlowGraphLab.Contracts;

namespace FlowGraphLab.Services;

public interface IFlowAnalysisService
{
    MaxFlowRunResultDto Run(FlowGraphDto graph);
}
