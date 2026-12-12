using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace OrbisExtract.App;

/// <summary>Uma leitura por segundo do próprio processo do OrbisExtract.</summary>
/// <param name="Cpu">Uso de CPU em % da máquina inteira (0 a 100).</param>
/// <param name="Memory">Memória física em uso (working set), em bytes.</param>
/// <param name="ReadRate">Leitura de arquivos, em bytes por segundo (negativo: indisponível).</param>
/// <param name="WriteRate">Gravação de arquivos, em bytes por segundo (negativo: indisponível).</param>
internal readonly record struct PerformanceSample(double Cpu, long Memory, double ReadRate, double WriteRate)
{
    public bool HasIo => ReadRate >= 0 && WriteRate >= 0;
}

internal readonly record struct PerformanceSummary(
    int Samples, double CpuAverage, double CpuPeak, long MemoryPeak,
    double ReadAverage, double ReadPeak, double WriteAverage, double WritePeak,
    ulong ReadTotal, ulong WriteTotal, bool HasIo);

/// <summary>
/// Mede CPU, memória e E/S de disco só do processo atual, enquanto uma extração roda.
/// Funciona sem permissões extras: Windows usa os contadores de E/S do processo; Linux e
/// Android leem /proc/self/io; onde nada disso existe, o disco fica como indisponível.
/// </summary>
internal sealed class PerformanceMonitor : IDisposable
{
    private readonly object _gate = new();
    private Timer? _timer;
    private Process? _process;
    private TimeSpan _lastCpu;
    private long _lastTicks;
    private ulong _lastRead, _lastWrite;
    private bool _ioAvailable;

    private int _samples;
    private double _cpuSum, _cpuPeak, _readSum, _readPeak, _writeSum, _writePeak;
    private long _memoryPeak;
    private ulong _readTotal, _writeTotal;

    /// <summary>Disparado numa thread do pool; quem escuta deve levar o dado para a interface.</summary>
    public event Action<PerformanceSample>? Sampled;

    /// <summary>Com a extração pausada nada é contabilizado, para não puxar a média para baixo.</summary>
    public volatile bool Paused;

    public void Start()
    {
        lock (_gate)
        {
            Stop();
            _process = Process.GetCurrentProcess();
            _samples = 0;
            _cpuSum = _cpuPeak = _readSum = _readPeak = _writeSum = _writePeak = 0;
            _memoryPeak = 0;
            _readTotal = _writeTotal = 0;
            Paused = false;
            Baseline();
            _timer = new Timer(_ => Tick(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>Resumo parcial do que foi medido até agora, sem parar a medição.</summary>
    public PerformanceSummary Snapshot()
    {
        lock (_gate) return Summarize();
    }

    public PerformanceSummary Stop()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
            _process?.Dispose();
            _process = null;
            return Summarize();
        }
    }

    private PerformanceSummary Summarize()
    {
        var n = Math.Max(_samples, 1);
        return new PerformanceSummary(
            _samples, _cpuSum / n, _cpuPeak, _memoryPeak,
            _readSum / n, _readPeak, _writeSum / n, _writePeak,
            _readTotal, _writeTotal, _ioAvailable);
    }

    public void Dispose() => Stop();

    private void Baseline()
    {
        _process!.Refresh();
        _lastCpu = _process.TotalProcessorTime;
        _lastTicks = Stopwatch.GetTimestamp();
        _ioAvailable = TryReadIo(out _lastRead, out _lastWrite);
    }

    private void Tick()
    {
        PerformanceSample sample;
        lock (_gate)
        {
            if (_process is null) return;
            try
            {
                _process.Refresh();
                var now = Stopwatch.GetTimestamp();
                var seconds = Math.Max((now - _lastTicks) / (double)Stopwatch.Frequency, 0.001);
                var cpuTime = _process.TotalProcessorTime;
                var cpu = Math.Clamp((cpuTime - _lastCpu).TotalSeconds / (seconds * Environment.ProcessorCount) * 100, 0, 100);
                double read = -1, write = -1;
                if (_ioAvailable && TryReadIo(out var r, out var w))
                {
                    read = (r - _lastRead) / seconds;
                    write = (w - _lastWrite) / seconds;
                    if (!Paused)
                    {
                        _readTotal += r - _lastRead;
                        _writeTotal += w - _lastWrite;
                    }
                    _lastRead = r;
                    _lastWrite = w;
                }
                _lastCpu = cpuTime;
                _lastTicks = now;
                if (Paused) return;
                sample = new PerformanceSample(cpu, _process.WorkingSet64, read, write);
                _samples++;
                _cpuSum += cpu;
                _cpuPeak = Math.Max(_cpuPeak, cpu);
                _memoryPeak = Math.Max(_memoryPeak, sample.Memory);
                if (sample.HasIo)
                {
                    _readSum += read;
                    _writeSum += write;
                    _readPeak = Math.Max(_readPeak, read);
                    _writePeak = Math.Max(_writePeak, write);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or IOException)
            {
                return;
            }
        }
        Sampled?.Invoke(sample);
    }

    // ---- Contadores de E/S do processo ----

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
        public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessIoCounters(IntPtr process, out IoCounters counters);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    private static bool TryReadIo(out ulong read, out ulong write)
    {
        read = write = 0;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                if (!GetProcessIoCounters(GetCurrentProcess(), out var counters)) return false;
                read = counters.ReadTransferCount;
                write = counters.WriteTransferCount;
                return true;
            }
            if (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
            {
                bool gotRead = false, gotWrite = false;
                foreach (var line in File.ReadLines("/proc/self/io"))
                {
                    if (line.StartsWith("rchar:", StringComparison.Ordinal))
                        gotRead = ulong.TryParse(line.AsSpan(6).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out read);
                    else if (line.StartsWith("wchar:", StringComparison.Ordinal))
                        gotWrite = ulong.TryParse(line.AsSpan(6).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out write);
                }
                return gotRead && gotWrite;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
        }
        return false;
    }
}
