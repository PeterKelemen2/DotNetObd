// ReSharper disable NotAccessedPositionalProperty.Global
// Properties are accessed by System.Text.Json via reflection at serialization time.
namespace DotNetObd.Api.Models;

public record SnapshotResponse(
    ConnectionStatus ConnectionStatus,
    long TimestampMs,
    Dictionary<string, double?> Values);

public record StatusResponse(
    ConnectionStatus ConnectionStatus,
    DateTimeOffset? LastConnectedAt);
