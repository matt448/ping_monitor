using System.Net.NetworkInformation;
using PingMonitor.App.Models;

namespace PingMonitor.App.Services;

public sealed class PingService
{
    public async Task<PingSample> ProbeAsync(string address, int timeoutMs, CancellationToken cancellationToken)
    {
        using var ping = new Ping();
        var timestamp = DateTimeOffset.Now;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var reply = await ping.SendPingAsync(address, timeoutMs);
            cancellationToken.ThrowIfCancellationRequested();
            if (reply.Status == IPStatus.Success)
            {
                return new PingSample(timestamp, reply.RoundtripTime, false, true);
            }

            var isTimeout = reply.Status == IPStatus.TimedOut;
            return new PingSample(timestamp, null, isTimeout, false, reply.Status.ToString());
        }
        catch (PingException ex)
        {
            return new PingSample(timestamp, null, false, false, ex.InnerException?.Message ?? ex.Message);
        }
        catch (Exception ex)
        {
            return new PingSample(timestamp, null, false, false, ex.Message);
        }
    }
}
