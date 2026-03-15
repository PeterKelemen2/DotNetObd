// ReSharper disable NotAccessedPositionalProperty.Global
// Properties are accessed by System.Text.Json via reflection at serialization time.
namespace DotNetObd.Api.Models;

public record PidValueDto(string Name, double? Value);

public record SnapshotResponse(
    ConnectionStatus ConnectionStatus,
    long TimestampMs,
    Dictionary<string, PidValueDto> Values);

public record StatusResponse(
    ConnectionStatus ConnectionStatus,
    DateTimeOffset? LastConnectedAt);

