using System.Text.Json.Serialization;
using DotNetObd.Api.Configuration;
using DotNetObd.Api.Configuration.Spotify;
using DotNetObd.Api.Endpoints;
using DotNetObd.Api.Endpoints.Spotify;
using DotNetObd.Api.Services;
using DotNetObd.Api.Services.Spotify;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddRazorPages();

builder.Services.Configure<ObdOptions>(builder.Configuration.GetSection(ObdOptions.SectionName));
builder.Services.Configure<SimulationOptions>(builder.Configuration.GetSection(SimulationOptions.SectionName));
builder.Services.Configure<SpotifyOptions>(builder.Configuration.GetSection(SpotifyOptions.SectionName));
var allowedOrigins = builder.Configuration.GetSection(CorsOptions.SectionName)
    .Get<CorsOptions>()?.AllowedOrigins ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            // Keep the API locked down unless origins are configured.
            policy.WithOrigins("http://localhost:5173");
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

builder.Services.AddSingleton<PidRegistry>();
builder.Services.AddSingleton<ScheduleStore>();
builder.Services.AddSingleton<ObdSettingsStore>();
builder.Services.AddSingleton<ObdDataStore>();
builder.Services.AddSingleton<SimulationStore>();
builder.Services.AddSingleton<SpotifyAuthStateStore>();
builder.Services.AddSingleton<SpotifyTokenService>();
builder.Services.AddSingleton<SpotifyApiClient>();
builder.Services.AddHostedService<ObdBackgroundService>();
builder.Services.AddHostedService<SimulatorBackgroundService>();

builder.Services.AddHttpClient("SpotifyApi", (sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<SpotifyOptions>>().Value;
    client.BaseAddress = new Uri(options.ApiBaseUrl.TrimEnd('/'));
});

builder.Services.AddHttpClient("SpotifyAuth", (sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<SpotifyOptions>>().Value;
    client.BaseAddress = new Uri(options.AccountsBaseUrl.TrimEnd('/'));
});

builder.Services.ConfigureHttpJsonOptions(opts =>
    opts.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseHttpsRedirection();
app.UseCors("FrontendCors");
app.UseStaticFiles();
app.MapRazorPages();
app.MapHealthEndpoints();
app.MapObdEndpoints();
app.MapScheduleEndpoints();
app.MapSettingsEndpoints();
app.MapSimulationEndpoints();
app.MapSpotifyEndpoints();

app.Run();

