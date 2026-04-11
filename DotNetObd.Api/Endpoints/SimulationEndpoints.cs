using DotNetObd.Api.Models;
using DotNetObd.Api.Services;

namespace DotNetObd.Api.Endpoints;

public static class SimulationEndpoints
{
    public static WebApplication MapSimulationEndpoints(this WebApplication app)
    {
        app.MapGet("/api/simulation", (SimulationStore store) =>
            Results.Ok(new { enabled = store.IsTestModeEnabled, config = store.Current }))
            .WithName("GetSimulation");

        app.MapPost("/api/simulation/config", (SimulationDocument document, SimulationStore store) =>
        {
            store.Save(document);
            return Results.Ok();
        })
        .WithName("SaveSimulationConfig");

        app.MapPost("/api/simulation/enable", (SimulationStore store) =>
        {
            store.SetTestModeEnabled(true);
            return Results.Ok();
        })
        .WithName("EnableSimulation");

        app.MapPost("/api/simulation/disable", (SimulationStore store) =>
        {
            store.SetTestModeEnabled(false);
            return Results.Ok();
        })
        .WithName("DisableSimulation");

        return app;
    }
}

