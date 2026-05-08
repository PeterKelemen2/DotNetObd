using System.Text.Json;
using System.Threading.Channels;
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

        app.MapGet("/obd/stream", async (
            HttpContext ctx,
            ObdDataStore store,
            PidRegistry registry,
            CancellationToken ct) =>
        {
            ctx.Response.Headers.ContentType = "text/event-stream";
            ctx.Response.Headers.CacheControl = "no-cache, no-store";
            ctx.Response.Headers["X-Accel-Buffering"] = "no"; // disable proxy buffering (nginx)
            ctx.Response.Headers.Connection = "keep-alive";

            // Coalescing channel: capacity 1, drop oldest. We only ever care about the latest snapshot.
            var channel = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

            void OnChanged() => channel.Writer.TryWrite(true);
            store.Changed += OnChanged;

            // Push initial snapshot immediately so the client doesn't wait for the next change.
            channel.Writer.TryWrite(true);

            var pidMeta = registry.All.ToDictionary(p => p.Code, p => p, StringComparer.OrdinalIgnoreCase);
            var jsonOpts = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };

            try
            {
                // Periodic keep-alive comments to detect dead connections.
                using var keepAlive = new PeriodicTimer(TimeSpan.FromSeconds(15));
                var keepAliveTask = Task.Run(async () =>
                {
                    try
                    {
                        while (await keepAlive.WaitForNextTickAsync(ct))
                            channel.Writer.TryWrite(false);
                    }
                    catch (OperationCanceledException) { }
                }, ct);

                await foreach (var isData in channel.Reader.ReadAllAsync(ct))
                {
                    if (!isData)
                    {
                        await ctx.Response.WriteAsync(": keep-alive\n\n", ct);
                        await ctx.Response.Body.FlushAsync(ct);
                        continue;
                    }

                    var (status, _, snapshot) = store.Read();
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

                    var payload = new SnapshotResponse(status, snapshot?.TimestampMs ?? 0, values);
                    var json = JsonSerializer.Serialize(payload, jsonOpts);
                    await ctx.Response.WriteAsync($"data: {json}\n\n", ct);
                    await ctx.Response.Body.FlushAsync(ct);
                }
            }
            catch (OperationCanceledException) { /* client disconnected */ }
            finally
            {
                store.Changed -= OnChanged;
                channel.Writer.TryComplete();
            }
        })
        .WithName("StreamSnapshot")
        .RequireCors("FrontendCors");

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
