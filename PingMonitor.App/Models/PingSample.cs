namespace PingMonitor.App.Models;

public sealed record PingSample(
    DateTimeOffset Timestamp,
    double? LatencyMilliseconds,
    bool IsTimeout,
    bool IsSuccess,
    string? ErrorMessage = null);
