using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotNetObd.Api.Pages;

public class IndexModel : PageModel
{
    private readonly ObdDataStore _store;

    public IndexModel(ObdDataStore store)
    {
        _store = store;
    }

    public SnapshotResponse Snapshot { get; private set; } = null!;

    public void OnGet()
    {
        var (status, _, snapshot) = _store.Read();

        var values = snapshot is null
            ? new Dictionary<string, PidValueDto>()
            : snapshot.Values.ToDictionary(
                kvp => kvp.Key,
                kvp => new PidValueDto(kvp.Value.Name, kvp.Value.Value));

        Snapshot = new SnapshotResponse(status, snapshot?.TimestampMs ?? 0, values);
    }
}

