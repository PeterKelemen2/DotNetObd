using DotNetObd.Api.Models;
using DotNetObd.Api.Services;

namespace DotNetObd.Api.Endpoints;

public static class ScheduleEndpoints
{
    public static WebApplication MapScheduleEndpoints(this WebApplication app)
    {
        app.MapGet("/api/schedule", (ScheduleStore store, PidRegistry registry) =>
            Results.Ok(new { schedule = store.Current, pids = registry.All }))
            .WithName("GetSchedule");

        app.MapPost("/api/schedule", (ScheduleDocument document, ScheduleStore store, PidRegistry registry) =>
        {
            // Validate group intervals and PID codes
            foreach (var group in document.Groups)
            {
                if (group.IntervalMs <= 0)
                    return Results.BadRequest(new { error = "All group intervals must be greater than 0." });

                var unknown = group.Pids.Where(c => !registry.TryGet(c, out _)).ToList();
                if (unknown.Count > 0)
                    return Results.BadRequest(new { error = "Unknown PID codes in group.", codes = unknown });
            }

            // Validate trigger fields and PID codes

            foreach (var trigger in document.Triggers)
            {
                if (!registry.TryGet(trigger.WatchedPid, out _))
                    return Results.BadRequest(new { error = $"Unknown watched PID: {trigger.WatchedPid}" });

                if (trigger.DeltaThreshold <= 0)
                    return Results.BadRequest(new { error = "Trigger deltaThreshold must be greater than 0." });

                if (trigger.DurationMs <= 0)
                    return Results.BadRequest(new { error = "Trigger durationMs must be greater than 0." });

                var unknownAffected = trigger.AffectedPids.Where(c => !registry.TryGet(c, out _)).ToList();
                if (unknownAffected.Count > 0)
                    return Results.BadRequest(new { error = "Unknown affected PID codes.", codes = unknownAffected });
            }

            store.Save(document);
            return Results.Ok();
        })
        .WithName("SaveSchedule");

        return app;
    }
}

