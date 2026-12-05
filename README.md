# Ping Monitor

A Windows desktop application for monitoring the reachability and latency of one or more IPv4 or IPv6 addresses.

![Ping Monitor application window](images/Screenshot1.png)

## Features

- Add and remove IP address targets.
- Probe each target once per second with a one-second timeout.
- View current status plus latest, average, and maximum latency.
- Inspect latency history on compact, interactive charts with 5-, 15-, 30-, and 60-minute display windows.
- Automatically scale each chart's vertical axis to the selected window's data, keeping a zero baseline and headroom above the maximum.
- Restore monitored targets after restarting the application.

## Requirements

- Windows
- .NET 8 SDK

## Run

From the repository root:

```powershell
dotnet run --project PingMonitor.App
```

Or open `PingMonitor.sln` in Visual Studio and run the `PingMonitor.App` project.

## Build

```powershell
dotnet build PingMonitor.sln
```

## Settings

The application saves the monitored target addresses to:

```text
%AppData%\PingMonitor\settings.json
```

The settings file is created automatically and is not stored in the repository.

## Dependencies

- [OxyPlot.Wpf](https://github.com/oxyplot/oxyplot) for latency chart rendering.