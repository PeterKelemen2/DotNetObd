using DotNetObd.Api.Models;
using DotNetObd.Api.Services;

namespace DotNetObd.Api.Endpoints;

public static class ObdEndpoints
{
    public static WebApplication MapObdEndpoints(this WebApplication app)
    {
        app.MapGet("/obd/snapshot", (ObdDataStore store) =>
        {
            var (status, _, snapshot) = store.Read();

            var values = snapshot is null
                ? new Dictionary<string, PidValueDto>()
                : snapshot.Values.ToDictionary(
                    kvp => kvp.Key,
                    kvp => new PidValueDto(kvp.Value.Name, kvp.Value.Value));

            return Results.Ok(new SnapshotResponse(status, snapshot?.TimestampMs ?? 0, values));
        })
        .WithName("GetSnapshot");

        app.MapGet("/obd/status", (ObdDataStore store) =>
        {
            var (status, lastConnectedAt, _) = store.Read();
            return Results.Ok(new StatusResponse(status, lastConnectedAt));
        })
        .WithName("GetStatus");

        return app;
    }
}

