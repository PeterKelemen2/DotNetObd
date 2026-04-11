using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using DotNetObd.Obd.Models;

namespace DotNetObd.Api.Endpoints;

public static class ObdEndpoints
{
    public static WebApplication MapObdEndpoints(this WebApplication app)
    {
        app.MapGet("/obd/snapshot", (ObdDataStore store, PidRegistry registry) =>
        {
            var (status, _, snapshot) = store.Read();

            var pidMeta = registry.All.ToDictionary(p => p.Code, p => p, StringComparer.OrdinalIgnoreCase);

            var values = snapshot is null
                ? new Dictionary<string, double?>()
                : snapshot.Values.ToDictionary(
                    kvp => kvp.Key,
                    kvp =>
                    {
                        var raw = kvp.Value.Value;
                        if (raw is null) return (double?)null;

                        var hint = pidMeta.TryGetValue(kvp.Key, out var meta)
                            ? meta.FormatHint
                            : PidFormatHint.TwoDecimals;

                        return (double?)RoundByFormatHint(raw.Value, hint);
                    });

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

    private static double RoundByFormatHint(double value, PidFormatHint hint)
        => hint switch
        {
            PidFormatHint.Integer => Math.Round(value, 0, MidpointRounding.AwayFromZero),
            PidFormatHint.OneDecimal => Math.Round(value, 1, MidpointRounding.AwayFromZero),
            PidFormatHint.TwoDecimals => Math.Round(value, 2, MidpointRounding.AwayFromZero),
            PidFormatHint.Percent => Math.Round(value, 1, MidpointRounding.AwayFromZero),
            _ => Math.Round(value, 2, MidpointRounding.AwayFromZero)
        };
}
