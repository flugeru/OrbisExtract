using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace OrbisExtract.App.Views;

/// <summary>Mini gráfico de linha com os últimos 60 segundos; o valor mais novo fica à direita.</summary>
internal sealed class Sparkline : Control
{
    private const int Capacity = 60;
    private readonly double[] _values = new double[Capacity];
    private readonly double _fixedMax;
    private readonly double _floor;
    private int _count;

    /// <param name="fixedMax">Teto fixo da escala (por exemplo 100 para CPU); 0 para escala automática.</param>
    /// <param name="floor">Menor teto aceito na escala automática, para o gráfico não "gritar" com valores baixos.</param>
    public Sparkline(double fixedMax, double floor)
    {
        _fixedMax = fixedMax;
        _floor = Math.Max(floor, 1e-9);
        Height = 36;
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        IsHitTestVisible = false;
    }

    public void Push(double value)
    {
        if (_count < Capacity) _values[_count++] = value;
        else
        {
            Array.Copy(_values, 1, _values, 0, Capacity - 1);
            _values[Capacity - 1] = value;
        }
        InvalidateVisual();
    }

    public void Clear()
    {
        _count = 0;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsInfinity(availableSize.Width) ? 120 : availableSize.Width, Height);

    public override void Render(DrawingContext context)
    {
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 2 || height <= 2) return;

        var baseline = new Pen(UiTheme.Brush(UiTheme.Outline), 1);
        context.DrawLine(baseline, new Point(0, height - 0.5), new Point(width, height - 0.5));
        if (_count < 2) return;

        var max = _fixedMax > 0 ? _fixedMax : _floor;
        if (_fixedMax <= 0)
            for (var i = 0; i < _count; i++) max = Math.Max(max, _values[i]);

        var step = width / (Capacity - 1);
        Point At(int index)
        {
            var x = width - (_count - 1 - index) * step;
            var y = height - 2 - Math.Clamp(_values[index] / max, 0, 1) * (height - 4);
            return new Point(x, y);
        }

        var line = new StreamGeometry();
        using (var g = line.Open())
        {
            g.BeginFigure(At(0), false);
            for (var i = 1; i < _count; i++) g.LineTo(At(i));
            g.EndFigure(false);
        }
        var area = new StreamGeometry();
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(At(0).X, height), true);
            for (var i = 0; i < _count; i++) g.LineTo(At(i));
            g.LineTo(new Point(At(_count - 1).X, height));
            g.EndFigure(true);
        }
        context.DrawGeometry(UiTheme.Tint(UiTheme.Primary, 0.16), null, area);
        context.DrawGeometry(null, new Pen(UiTheme.Brush(UiTheme.Primary), 1.6, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), line);
    }
}
