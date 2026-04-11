using System.Text.Json;
using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotNetObd.Api.Pages;

public class IndexModel : PageModel
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ObdDataStore _store;
    private readonly PidRegistry _registry;

    public IndexModel(ObdDataStore store, PidRegistry registry)
    {
        _store = store;
        _registry = registry;
    }

    public SnapshotResponse Snapshot { get; private set; } = null!;

    public Dictionary<string, PidInfo> PidMetaByCode { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    // Serialized once for client-side refresh rendering.
    public string PidMetaJson { get; private set; } = "{}";

    public void OnGet()
    {
        var (status, _, snapshot) = _store.Read();

        var values = snapshot is null
            ? new Dictionary<string, double?>()
            : snapshot.Values.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Value);

        PidMetaByCode = _registry.All
            .ToDictionary(p => p.Code, p => p, StringComparer.OrdinalIgnoreCase);
        PidMetaJson = JsonSerializer.Serialize(PidMetaByCode, JsonOpts);

        Snapshot = new SnapshotResponse(status, snapshot?.TimestampMs ?? 0, values);
    }
}
