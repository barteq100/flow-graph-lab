using FlowGraphLab.Contracts;

namespace FlowGraphLab.Services;

public interface IGraphValidationService
{
    FlowValidationResultDto Validate(FlowGraphDto graph);
}
