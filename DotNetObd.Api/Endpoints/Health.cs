namespace DotNetObd.Api.Endpoints;

public static class Health
{
    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () =>
            {
                return Results.Ok();
            })
            .WithName("GetHealth");

        return app;
    }
}