namespace PingMonitor.App.Services;

public sealed class MonitoringCoordinator : IAsyncDisposable
{
    private readonly PingService _pingService;
    private readonly Dictionary<string, TargetMonitor> _monitors = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeSpan _interval;
    private readonly int _timeoutMs;

    public MonitoringCoordinator(PingService pingService, TimeSpan interval, int timeoutMs)
    {
        _pingService = pingService;
        _interval = interval;
        _timeoutMs = timeoutMs;
    }

    public bool Contains(string address) => _monitors.ContainsKey(address);

    public bool AddAndStart(string address, Action<Models.PingSample> onSample)
    {
        if (_monitors.ContainsKey(address))
        {
            return false;
        }

        var monitor = new TargetMonitor(address, _pingService, _interval, _timeoutMs, onSample);
        _monitors[address] = monitor;
        monitor.Start();
        return true;
    }

    public async Task<bool> RemoveAsync(string address)
    {
        if (!_monitors.Remove(address, out var monitor))
        {
            return false;
        }

        await monitor.StopAsync();
        monitor.Dispose();
        return true;
    }

    public async Task StopAllAsync()
    {
        foreach (var monitor in _monitors.Values)
        {
            await monitor.StopAsync();
            monitor.Dispose();
        }

        _monitors.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAllAsync();
    }
}
