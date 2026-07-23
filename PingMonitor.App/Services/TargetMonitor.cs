using PingMonitor.App.Models;

namespace PingMonitor.App.Services;

public sealed class TargetMonitor : IDisposable
{
    private readonly PingService _pingService;
    private readonly TimeSpan _interval;
    private readonly int _timeoutMs;
    private readonly Action<PingSample> _onSample;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _loopTask;

    public TargetMonitor(
        string address,
        PingService pingService,
        TimeSpan interval,
        int timeoutMs,
        Action<PingSample> onSample)
    {
        Address = address;
        _pingService = pingService;
        _interval = interval;
        _timeoutMs = timeoutMs;
        _onSample = onSample;
    }

    public string Address { get; }

    public void Start()
    {
        if (_loopTask is { IsCompleted: false })
        {
            return;
        }

        _cancellationTokenSource = new CancellationTokenSource();
        _loopTask = Task.Run(() => RunLoopAsync(_cancellationTokenSource.Token));
    }

    public async Task StopAsync()
    {
        if (_cancellationTokenSource is null)
        {
            return;
        }

        _cancellationTokenSource.Cancel();

        if (_loopTask is not null)
        {
            try
            {
                await _loopTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = null;
        _loopTask = null;
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var sample = await _pingService.ProbeAsync(Address, _timeoutMs, cancellationToken);
            _onSample(sample);

            try
            {
                await Task.Delay(_interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _loopTask = null;
    }
}
