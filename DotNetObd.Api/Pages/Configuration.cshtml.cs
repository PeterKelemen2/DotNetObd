using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotNetObd.Api.Pages;

public class ConfigurationModel : PageModel
{
    private readonly ObdSettingsStore _settingsStore;
    private readonly ObdDataStore _store;

    public ConfigurationModel(ObdSettingsStore settingsStore, ObdDataStore store)
    {
        _settingsStore = settingsStore;
        _store = store;
    }

    [BindProperty]
    public string SerialPort { get; set; } = string.Empty;

    [BindProperty]
    public int BaudRate { get; set; }

    public ConnectionStatus ConnectionStatus { get; private set; }
    public DateTimeOffset? LastConnectedAt { get; private set; }

    public void OnGet()
    {
        SerialPort = _settingsStore.Current.SerialPort;
        BaudRate = _settingsStore.Current.BaudRate;
        var (status, lastConnectedAt, _) = _store.Read();
        ConnectionStatus = status;
        LastConnectedAt = lastConnectedAt;
    }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(SerialPort))
            ModelState.AddModelError(nameof(SerialPort), "Serial port must not be empty.");

        if (BaudRate <= 0)
            ModelState.AddModelError(nameof(BaudRate), "Baud rate must be a positive number.");

        if (!ModelState.IsValid)
        {
            var (status, lastConnectedAt, _) = _store.Read();
            ConnectionStatus = status;
            LastConnectedAt = lastConnectedAt;
            return Page();
        }

        _settingsStore.Save(SerialPort.Trim(), BaudRate);
        TempData["SettingsSaved"] = true;
        return RedirectToPage();
    }
}
