using System.Text.Json;
using DotNetObd.Api.Models;
using DotNetObd.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotNetObd.Api.Pages;

public class ScheduleModel : PageModel
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ScheduleStore _scheduleStore;
    private readonly PidRegistry _pidRegistry;

    public ScheduleModel(ScheduleStore scheduleStore, PidRegistry pidRegistry)
    {
        _scheduleStore = scheduleStore;
        _pidRegistry = pidRegistry;
    }

    public string AllPidsJson { get; private set; } = "[]";
    public string ScheduleJson { get; private set; } = "{}";

    public void OnGet()
    {
        AllPidsJson = JsonSerializer.Serialize(_pidRegistry.All, JsonOpts);
        ScheduleJson = JsonSerializer.Serialize(_scheduleStore.Current, JsonOpts);
    }
}

