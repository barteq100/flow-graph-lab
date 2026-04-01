# Flow Graph Lab

Flow Graph Lab is a Blazor Web App for learning flow networks. You can draw a directed graph, assign edge capacities, mark a source and sink, and step through the Edmonds-Karp max-flow algorithm with residual-state playback.

## Stack

- .NET 10 / ASP.NET Core 10
- Blazor Web App
- Cytoscape.js via JS interop for graph editing
- Minimal APIs for validation and max-flow execution
- xUnit for algorithm and API tests

## Features

- Drag and drop nodes on an interactive graph canvas
- Create directed edges by dragging from one node to another
- Edit node labels and edge capacities
- Mark one source and one sink
- Validate graph shape before analysis
- Run Edmonds-Karp max flow with step-by-step playback
- Export and import graphs as JSON

## Local development

```powershell
cd "E:\My Repos\flow-graph-lab"
dotnet run --project .\FlowGraphLab\FlowGraphLab.csproj
```

Then open the local HTTPS URL shown by ASP.NET Core.

## Tests

```powershell
cd "E:\My Repos\flow-graph-lab"
dotnet test
```
