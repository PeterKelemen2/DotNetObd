namespace DotNetObd.Elm327;

internal class Elm327Response
{
    public List<string> DataLines { get; } = new();
    public bool IsNoData { get; init; }
    public bool IsError { get; init; }
    public string? ErrorMessage { get; init; }
}