using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Linq;
using Avalonia.Threading;
using OrbisExtract.App.Localization;

namespace OrbisExtract.App.Views;

/// <summary>Medidor de desempenho da tela inicial: CPU, memória e disco do OrbisExtract na extração.</summary>
public sealed partial class MainView
{
    private enum MeterState { Idle, Live, Finished }

    private sealed record Tile(TextBlock Value, TextBlock Detail, Sparkline Chart);

    private readonly PerformanceMonitor _performance = new();
    private MeterState _meterState = MeterState.Idle;
    private PerformanceSample _lastSample;
    private PerformanceSummary _lastSummary;
    private bool _meterHasData;
    private Tile _cpuTile = null!, _memoryTile = null!, _readTile = null!, _writeTile = null!;
    private TextBlock _meterStatus = null!;

    private Control CreatePerformanceCard()
    {
        _meterStatus = UiTheme.Text("", 12, UiTheme.TextSecondary);
        _meterStatus.TextWrapping = TextWrapping.NoWrap;
        SetLocalized(_meterStatus, () => AppLanguage.Text(_meterState switch
        {
            MeterState.Live => "Medindo ao vivo",
            MeterState.Finished => "Última extração",
            _ => "Aguardando a extração"
        }));

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        var titles = new StackPanel
        {
            Spacing = 3,
            Children =
            {
                UiTheme.Text("Desempenho", 16, UiTheme.TextPrimary, FontWeight.SemiBold),
                UiTheme.Text("Mede só o uso do OrbisExtract durante a extração.", 12, UiTheme.TextSecondary)
            }
        };
        header.Children.Add(titles);
        _meterStatus.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(_meterStatus, 1);
        header.Children.Add(_meterStatus);

        (_cpuTile, var cpu) = MakeTile("CPU", 100, 100);
        (_memoryTile, var memory) = MakeTile("Memória", 0, 256 * 1024 * 1024);
        (_readTile, var read) = MakeTile("Leitura de disco", 0, 8 * 1024 * 1024);
        (_writeTile, var write) = MakeTile("Gravação de disco", 0, 8 * 1024 * 1024);

        var tiles = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        foreach (var tile in new[] { cpu, memory, read, write }) tiles.Children.Add(tile);
        void Arrange(double width)
        {
            var columns = width >= 700 ? 4 : 2;
            tiles.ColumnDefinitions = new ColumnDefinitions(string.Join(",", new string[columns].Select(_ => "*")));
            tiles.RowDefinitions = new RowDefinitions(string.Join(",", new string[4 / columns].Select(_ => "Auto")));
            for (var i = 0; i < 4; i++)
            {
                Grid.SetColumn(tiles.Children[i], i % columns);
                Grid.SetRow(tiles.Children[i], i / columns);
            }
        }
        Arrange(1000);
        tiles.SizeChanged += (_, e) => Arrange(e.NewSize.Width);

        _performance.Sampled += sample => Dispatcher.UIThread.Post(() => OnPerformanceSample(sample));
        DetachedFromVisualTree += (_, _) => _performance.Stop();
        RefreshMeter();
        return UiTheme.Card(new StackPanel { Spacing = UiTheme.SectionGap, Children = { header, tiles } });
    }

    private (Tile Tile, Control Visual) MakeTile(string label, double fixedMax, double floor)
    {
        var value = UiTheme.Text("—", 22, UiTheme.TextPrimary, FontWeight.SemiBold);
        value.TextWrapping = TextWrapping.NoWrap;
        var detail = UiTheme.Text("", 11, UiTheme.TextDisabled);
        detail.TextWrapping = TextWrapping.NoWrap;
        detail.TextTrimming = TextTrimming.CharacterEllipsis;
        var chart = new Sparkline(fixedMax, floor);
        var box = new Border
        {
            Background = UiTheme.Brush(UiTheme.Background),
            BorderBrush = UiTheme.Brush(UiTheme.Outline),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(UiTheme.ControlRadius),
            Padding = new Thickness(14, 12),
            Child = new StackPanel
            {
                Spacing = 4,
                Children = { UiTheme.Text(label, 12, UiTheme.TextSecondary, FontWeight.Medium), value, detail, new Border { Margin = new Thickness(0, 6, 0, 0), Child = chart } }
            }
        };
        return (new Tile(value, detail, chart), box);
    }

    // ===================== Ciclo de vida =====================

    private void StartPerformance()
    {
        foreach (var tile in new[] { _cpuTile, _memoryTile, _readTile, _writeTile }) tile.Chart.Clear();
        _meterHasData = false;
        _meterState = MeterState.Live;
        RefreshMeter();
        _performance.Start();
    }

    private PerformanceSummary StopPerformance()
    {
        var summary = _performance.Stop();
        _lastSummary = summary;
        _meterState = summary.Samples > 0 ? MeterState.Finished : MeterState.Idle;
        RefreshMeter();
        return summary;
    }

    private void OnPerformanceSample(PerformanceSample sample)
    {
        if (_meterState != MeterState.Live) return;
        _lastSample = sample;
        _meterHasData = true;
        _cpuTile.Chart.Push(sample.Cpu);
        _memoryTile.Chart.Push(sample.Memory);
        if (sample.HasIo)
        {
            _readTile.Chart.Push(sample.ReadRate);
            _writeTile.Chart.Push(sample.WriteRate);
        }
        RefreshMeter();
    }

    private string PerformanceLogLine(PerformanceSummary summary)
    {
        var peak = AppLanguage.Text("pico");
        var average = AppLanguage.Text("média");
        var text = $"{AppLanguage.Text("Desempenho")}: CPU {summary.CpuAverage:0}% ({peak} {summary.CpuPeak:0}%) · " +
                   $"{AppLanguage.Text("Memória")} {peak} {FormatSize((ulong)summary.MemoryPeak)}";
        if (summary.HasIo)
            text += $" · {AppLanguage.Text("Leitura de disco")} {average} {FormatRate(summary.ReadAverage)} · " +
                    $"{AppLanguage.Text("Gravação de disco")} {average} {FormatRate(summary.WriteAverage)}";
        return text + ".";
    }

    // ===================== Exibição =====================

    private static string FormatRate(double bytesPerSecond) => FormatSize((ulong)Math.Max(bytesPerSecond, 0)) + "/s";

    private void RefreshMeter()
    {
        var finished = _meterState == MeterState.Finished;
        var has = _meterHasData || finished;
        // Ao vivo, médias e picos vêm do coletor; depois da extração, do resumo final.
        var summary = finished ? _lastSummary : _meterState == MeterState.Live ? _performance.Snapshot() : default;
        var sample = _lastSample;
        var ioKnown = finished ? summary.HasIo : sample.HasIo;
        var waiting = AppLanguage.Text("Aguardando a extração");

        SetLocalized(_meterStatus, () => AppLanguage.Text(_meterState switch
        {
            MeterState.Live => "Medindo ao vivo",
            MeterState.Finished => "Última extração",
            _ => "Aguardando a extração"
        }));

        SetLocalized(_cpuTile.Value, () => has ? $"{(finished ? summary.CpuAverage : sample.Cpu):0}%" : "—");
        SetLocalized(_cpuTile.Detail, () => has
            ? $"{AppLanguage.Text("média")} {summary.CpuAverage:0}% · {AppLanguage.Text("pico")} {summary.CpuPeak:0}%"
            : AppLanguage.Text("Aguardando a extração"));

        SetLocalized(_memoryTile.Value, () => has ? FormatSize((ulong)Math.Max(finished ? summary.MemoryPeak : sample.Memory, 0)) : "—");
        SetLocalized(_memoryTile.Detail, () => has
            ? $"{AppLanguage.Text("pico")} {FormatSize((ulong)Math.Max(summary.MemoryPeak, 0))}"
            : AppLanguage.Text("Aguardando a extração"));

        void Disk(Tile tile, double now, double average, double peak, ulong total)
        {
            SetLocalized(tile.Value, () => has && ioKnown ? FormatRate(finished ? average : now) : "—");
            SetLocalized(tile.Detail, () => !has
                ? AppLanguage.Text("Aguardando a extração")
                : !ioKnown ? AppLanguage.Text("Indisponível neste sistema")
                : $"{AppLanguage.Text("pico")} {FormatRate(peak)} · {AppLanguage.Text("total")} {FormatSize(total)}");
        }
        Disk(_readTile, sample.ReadRate, summary.ReadAverage, summary.ReadPeak, summary.ReadTotal);
        Disk(_writeTile, sample.WriteRate, summary.WriteAverage, summary.WritePeak, summary.WriteTotal);
        _ = waiting;
    }
}
