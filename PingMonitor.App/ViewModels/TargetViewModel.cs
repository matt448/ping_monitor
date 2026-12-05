using System.Windows.Threading;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;
using PingMonitor.App.Infrastructure;
using PingMonitor.App.Models;

namespace PingMonitor.App.ViewModels;

public sealed class TargetViewModel : ObservableObject
{
    private readonly Dispatcher _dispatcher;
    private readonly TimeSpan _retentionWindow;
    private readonly DateTimeAxis _timeAxis;
    private readonly LinearAxis _latencyAxis;
    private readonly LineSeries _lineSeries;
    private readonly List<RectangleAnnotation> _failureAnnotations = new();
    private readonly TimeSpan _failureSliceWidth = TimeSpan.FromSeconds(1);
    private TimeSpan _displayWindow;
    private DateTime _lastSampleTime = DateTime.Now;
    private bool _lastSampleWasFailure;
    private string _latestLatency = "-";
    private string _averageLatency = "-";
    private string _maxLatency = "-";
    private string _status = "Starting";
    private string _lastUpdated = "-";

    public TargetViewModel(
        string address,
        Dispatcher dispatcher,
        TimeSpan retentionWindow,
        TimeSpan displayWindow)
    {
        Address = address;
        _dispatcher = dispatcher;
        _retentionWindow = retentionWindow;
        _displayWindow = displayWindow;

        _lineSeries = new LineSeries
        {
            Title = "Latency (ms)",
            StrokeThickness = 2,
            MarkerType = MarkerType.None
        };

        PlotModel = new PlotModel
        {
            Background = OxyColors.White,
            Padding = new OxyThickness(8, 8, 8, 0)
        };

        _timeAxis = new DateTimeAxis
        {
            Position = AxisPosition.Bottom,
            StringFormat = "HH:mm:ss",
            Title = "Time",
            IntervalType = DateTimeIntervalType.Seconds,
            MinorIntervalType = DateTimeIntervalType.Seconds
        };

        PlotModel.Axes.Add(_timeAxis);

        _latencyAxis = new LinearAxis
        {
            Position = AxisPosition.Left,
            Title = "ms",
            Minimum = 0,
            Maximum = 1
        };

        PlotModel.Axes.Add(_latencyAxis);

        PlotModel.Series.Add(_lineSeries);
        UpdateTimeAxis();
    }

    public string Address { get; }

    public PlotModel PlotModel { get; }

    public IPlotController PlotController { get; } = new PlotController();

    public string LatestLatency
    {
        get => _latestLatency;
        private set => SetProperty(ref _latestLatency, value);
    }

    public string AverageLatency
    {
        get => _averageLatency;
        private set => SetProperty(ref _averageLatency, value);
    }

    public string MaxLatency
    {
        get => _maxLatency;
        private set => SetProperty(ref _maxLatency, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string LastUpdated
    {
        get => _lastUpdated;
        private set => SetProperty(ref _lastUpdated, value);
    }

    public void SetDisplayWindow(TimeSpan displayWindow)
    {
        _ = _dispatcher.InvokeAsync(() =>
        {
            _displayWindow = displayWindow;
            UpdateWindowStats();
            UpdateTimeAxis();
            PlotModel.InvalidatePlot(false);
        });
    }

    public void HandleSample(PingSample sample)
    {
        _ = _dispatcher.InvokeAsync(() =>
        {
            _lastSampleTime = sample.Timestamp.LocalDateTime;

            if (sample.IsSuccess && sample.LatencyMilliseconds.HasValue)
            {
                _lineSeries.Points.Add(new DataPoint(
                    DateTimeAxis.ToDouble(sample.Timestamp.LocalDateTime),
                    sample.LatencyMilliseconds.Value));

                _lastSampleWasFailure = false;

                LatestLatency = $"{sample.LatencyMilliseconds.Value:F0} ms";
                Status = "Online";
            }
            else if (sample.IsTimeout)
            {
                AddFailureBar(sample.Timestamp.LocalDateTime);
                _lastSampleWasFailure = true;

                Status = "Timeout";
                LatestLatency = "Timeout";
            }
            else
            {
                AddFailureBar(sample.Timestamp.LocalDateTime);
                _lastSampleWasFailure = true;
                Status = string.IsNullOrWhiteSpace(sample.ErrorMessage) ? "Error" : sample.ErrorMessage!;
                LatestLatency = "-";
            }

            LastUpdated = sample.Timestamp.LocalDateTime.ToString("HH:mm:ss");
            PruneOldPoints(DateTimeAxis.ToDouble(sample.Timestamp.LocalDateTime - _retentionWindow));
            UpdateWindowStats();
            UpdateTimeAxis();
            PlotModel.InvalidatePlot(true);
        });
    }

    private void UpdateTimeAxis()
    {
        var end = _lastSampleTime;
        var start = end - _displayWindow;
        _timeAxis.Minimum = DateTimeAxis.ToDouble(start);
        _timeAxis.Maximum = DateTimeAxis.ToDouble(end);
    }

    private void PruneOldPoints(double cutoff)
    {
        while (_lineSeries.Points.Count > 0 && _lineSeries.Points[0].X < cutoff)
        {
            _lineSeries.Points.RemoveAt(0);
        }

        while (_failureAnnotations.Count > 0 && _failureAnnotations[0].MaximumX < cutoff)
        {
            PlotModel.Annotations.Remove(_failureAnnotations[0]);
            _failureAnnotations.RemoveAt(0);
        }
    }

    private void AddFailureBar(DateTime timestamp)
    {
        var halfWidth = TimeSpan.FromTicks(_failureSliceWidth.Ticks / 2);
        var start = DateTimeAxis.ToDouble(timestamp - halfWidth);
        var end = DateTimeAxis.ToDouble(timestamp + halfWidth);

        if (_lastSampleWasFailure && _failureAnnotations.Count > 0)
        {
            var previous = _failureAnnotations[^1];
            previous.MaximumX = Math.Max(previous.MaximumX, end);
            return;
        }

        var annotation = new RectangleAnnotation
        {
            MinimumX = start,
            MaximumX = end,
            MinimumY = double.NegativeInfinity,
            MaximumY = double.PositiveInfinity,
            Fill = OxyColor.FromAColor(80, OxyColors.Red),
            Stroke = OxyColor.FromAColor(180, OxyColors.Red),
            StrokeThickness = 1,
            Layer = AnnotationLayer.BelowSeries
        };

        _failureAnnotations.Add(annotation);
        PlotModel.Annotations.Add(annotation);
    }

    private void UpdateWindowStats()
    {
        var cutoff = DateTimeAxis.ToDouble(_lastSampleTime - _displayWindow);
        var values = _lineSeries.Points
            .Where(point => point.X >= cutoff)
            .Where(point => !double.IsNaN(point.Y))
            .Select(point => point.Y)
            .ToList();

        if (values.Count == 0)
        {
            AverageLatency = "-";
            MaxLatency = "-";
            _latencyAxis.Maximum = 1;
            return;
        }

        var average = values.Average();
        var max = values.Max();
        _latencyAxis.Maximum = Math.Max(1, max * 1.1);
        AverageLatency = $"{average:F0} ms";
        MaxLatency = $"{max:F0} ms";
    }
}
