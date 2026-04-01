using FlowGraphLab.Components;
using FlowGraphLab.Contracts;
using FlowGraphLab.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IGraphValidationService, GraphValidationService>();
builder.Services.AddSingleton<IFlowAnalysisService, EdmondsKarpFlowAnalysisService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

var flowApi = app.MapGroup("/api/flow");

flowApi.MapPost("/validate", (FlowGraphDto graph, IGraphValidationService validator) =>
{
    return Results.Ok(validator.Validate(graph));
});

flowApi.MapPost("/max-flow", (FlowGraphDto graph, IGraphValidationService validator, IFlowAnalysisService analysis) =>
{
    var validation = validator.Validate(graph);
    if (!validation.IsValid)
    {
        return Results.BadRequest(validation);
    }

    return Results.Ok(analysis.Run(graph));
});

app.Run();

public partial class Program;
