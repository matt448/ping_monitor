namespace PingMonitor.App.Models;

public sealed class AppSettings
{
    public List<string> Targets { get; set; } = new();
}
