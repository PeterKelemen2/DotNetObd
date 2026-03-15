using DotNetObd.Api.Configuration;
using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Pages;

public class ConfigurationModel : PageModel
{
    private readonly ObdOptions _options;
    private readonly ObdDataStore _store;

    public ConfigurationModel(IOptionsSnapshot<ObdOptions> options, ObdDataStore store)
    {
        _options = options.Value;
        _store = store;
    }

    public ObdOptions Options { get; private set; } = null!;
    public ConnectionStatus ConnectionStatus { get; private set; }
    public DateTimeOffset? LastConnectedAt { get; private set; }

    public void OnGet()
    {
        Options = _options;
        var (status, lastConnectedAt, _) = _store.Read();
        ConnectionStatus = status;
        LastConnectedAt = lastConnectedAt;
    }
}

