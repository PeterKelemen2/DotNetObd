using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotNetObd.Api.Endpoints;

public static class SettingsEndpoints
{
    public static WebApplication MapSettingsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/settings", (ObdSettingsStore store) =>
            Results.Ok(new { store.Current.SerialPort, store.Current.BaudRate }))
            .WithName("GetSettings");

        app.MapPost("/api/settings", (
            [FromBody] SaveSettingsRequest request,
            ObdSettingsStore store) =>
        {
            if (string.IsNullOrWhiteSpace(request.SerialPort))
                return Results.BadRequest(new { error = "Serial port must not be empty." });

            if (request.BaudRate <= 0)
                return Results.BadRequest(new { error = "Baud rate must be a positive number." });

            store.Save(request.SerialPort.Trim(), request.BaudRate);
            return Results.Ok();
        })
        .WithName("SaveSettings");

        return app;
    }
}

public record SaveSettingsRequest(string SerialPort, int BaudRate);

