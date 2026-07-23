using System.Collections.ObjectModel;
using System.Net;
using System.Windows.Threading;
using PingMonitor.App.Infrastructure;
using PingMonitor.App.Services;

namespace PingMonitor.App.ViewModels;

public sealed class MainViewModel : ObservableObject, IAsyncDisposable
{
    private readonly MonitoringCoordinator _monitoringCoordinator;
    private readonly SettingsService _settingsService;
    private readonly Dispatcher _dispatcher;
    private string _addressInput = string.Empty;
    private string _validationMessage = string.Empty;
    private int _selectedDisplayWindowMinutes = 60;

    public MainViewModel()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _settingsService = new SettingsService();
        _monitoringCoordinator = new MonitoringCoordinator(
            new PingService(),
            interval: TimeSpan.FromSeconds(1),
            timeoutMs: 1000);

        Targets = new ObservableCollection<TargetViewModel>();
        DisplayWindowOptions = new ObservableCollection<int> { 5, 15, 30, 60 };

        AddTargetCommand = new RelayCommand(AddTarget);
        RemoveTargetCommand = new RelayCommand(RemoveTarget);
    }

    public ObservableCollection<TargetViewModel> Targets { get; }

    public ObservableCollection<int> DisplayWindowOptions { get; }

    public RelayCommand AddTargetCommand { get; }

    public RelayCommand RemoveTargetCommand { get; }

    public string AddressInput
    {
        get => _addressInput;
        set
        {
            if (SetProperty(ref _addressInput, value))
            {
                ValidationMessage = string.Empty;
            }
        }
    }

    public string ValidationMessage
    {
        get => _validationMessage;
        private set => SetProperty(ref _validationMessage, value);
    }

    public int SelectedDisplayWindowMinutes
    {
        get => _selectedDisplayWindowMinutes;
        set
        {
            if (!SetProperty(ref _selectedDisplayWindowMinutes, value))
            {
                return;
            }

            var displayWindow = TimeSpan.FromMinutes(value);
            foreach (var target in Targets)
            {
                target.SetDisplayWindow(displayWindow);
            }
        }
    }

    public async Task InitializeAsync()
    {
        var savedTargets = await _settingsService.LoadTargetsAsync();

        foreach (var target in savedTargets)
        {
            AddTargetInternal(target);
        }
    }

    public async Task ShutdownAsync()
    {
        await _settingsService.SaveTargetsAsync(Targets.Select(target => target.Address));
        await _monitoringCoordinator.StopAllAsync();
    }

    private void AddTarget()
    {
        var address = AddressInput.Trim();
        if (string.IsNullOrWhiteSpace(address))
        {
            ValidationMessage = "Enter an IP address.";
            return;
        }

        if (!IPAddress.TryParse(address, out _))
        {
            ValidationMessage = "Enter a valid IPv4 or IPv6 address.";
            return;
        }

        if (!AddTargetInternal(address))
        {
            ValidationMessage = "That IP is already being monitored.";
            return;
        }

        AddressInput = string.Empty;
        ValidationMessage = string.Empty;
    }

    private bool AddTargetInternal(string address)
    {
        if (_monitoringCoordinator.Contains(address))
        {
            return false;
        }

        var viewModel = new TargetViewModel(
            address,
            _dispatcher,
            TimeSpan.FromHours(1),
            TimeSpan.FromMinutes(SelectedDisplayWindowMinutes));

        var added = _monitoringCoordinator.AddAndStart(address, viewModel.HandleSample);
        if (!added)
        {
            return false;
        }

        Targets.Add(viewModel);
        return true;
    }

    private async void RemoveTarget(object? parameter)
    {
        if (parameter is not TargetViewModel target)
        {
            return;
        }

        var removed = await _monitoringCoordinator.RemoveAsync(target.Address);
        if (removed)
        {
            _ = _dispatcher.InvokeAsync(() => Targets.Remove(target));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ShutdownAsync();
    }
}
