using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using System.Collections.Generic;
using Button = Avalonia.Controls.Button;

namespace OrbisExtract.App.Views;

/// <summary>Tokens (cores, tipografia) e fábricas de controles do tema escuro Material 3.</summary>
public static class UiTheme
{
    public const string Background = "#0B0F14";
    public const string Surface = "#151B24";
    public const string SurfaceElevated = "#1D2530";
    public const string Outline = "#2B3542";
    public const string Primary = "#B9A7FF";
    public const string PrimaryContainer = "#29243B";
    public const string OnPrimary = "#1A1033";
    public const string Progress = Primary;
    public const string Success = "#71D6A3";
    public const string Warning = "#FFCC80";
    public const string Error = "#FF8A8A";
    public const string TextPrimary = "#F5F7FA";
    public const string TextSecondary = "#AAB4C3";
    public const string TextDisabled = "#667181";
    public const double CardRadius = 16;
    public const double ControlRadius = 12;
    public const double CompactGap = 8;
    public const double SectionGap = 16;
    public const double CardPadding = 24;
    public const double PageGap = 24;
    public const double GridGap = 20;

    public static readonly FontFamily Mono = new("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");

    /// <summary>Ícones de traço fino (grade 24, pontas arredondadas), no mesmo desenho do flugel.dev.</summary>
    public static Control Icon(string name, double size = 22, string color = Primary)
    {
        var grid = new Grid { Width = 24, Height = 24 };
        void Line(string data) => grid.Children.Add(new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(data), Stroke = Brush(color), StrokeThickness = 1.7,
            StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round
        });
        switch (name)
        {
            case "history":
                Line("M4 5 L4 10 L9 10 M4 10 A8 8 0 1 1 6 17 M12 7 L12 12 L16 14");
                break;
            case "tune":
                Line("M4 7 L9 7 M15 7 L20 7 M4 17 L9 17 M15 17 L20 17");
                Line("M12 4 A3 3 0 1 1 12 10 A3 3 0 1 1 12 4 M12 14 A3 3 0 1 1 12 20 A3 3 0 1 1 12 14");
                break;
            case "info":
                Line("M12 3 A9 9 0 1 1 12 21 A9 9 0 1 1 12 3 M12 11 L12 16");
                grid.Children.Add(new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 2, Height = 2, Fill = Brush(color),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 7, 0, 0)
                });
                break;
            case "open_in_new":
                Line("M7 17 L17 7 M8.5 7 L17 7 L17 15.5");
                break;
        }
        return new Viewbox { Width = size, Height = size, Child = grid, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    private static readonly Dictionary<string, IBrush> Cache = new();

    public static IBrush Brush(string hex)
    {
        if (!Cache.TryGetValue(hex, out var brush))
            Cache[hex] = brush = new SolidColorBrush(Color.Parse(hex)).ToImmutable();
        return brush;
    }

    public static TextBlock Text(string text, double size = 15, string color = TextPrimary,
        FontWeight weight = FontWeight.Normal) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = weight,
        Foreground = Brush(color),
        TextWrapping = TextWrapping.Wrap
    };

    public static Border Card(Control child, double padding = CardPadding) => new()
    {
        Background = Brush(Surface),
        BorderBrush = Brush(Outline),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(CardRadius),
        Padding = new Thickness(padding),
        Child = child
    };

    public static Border Chip(string text) => new()
    {
        Background = Brush(SurfaceElevated),
        BorderBrush = Brush(Outline),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(10, 4),
        Margin = new Thickness(0, 0, 8, 8),
        Child = Text(text, 12, TextSecondary, FontWeight.Medium)
    };

    public static Button PrimaryButton(string text) => Styled(new Button
    {
        Content = text,
        Background = Brush(Primary),
        Foreground = Brush(OnPrimary),
        BorderThickness = new Thickness(0),
        FontWeight = FontWeight.SemiBold
    });

    public static Button OutlinedButton(string text) => Styled(new Button
    {
        Content = text,
        Background = Brushes.Transparent,
        Foreground = Brush(Primary),
        BorderBrush = Brush(Outline),
        BorderThickness = new Thickness(1)
    });

    public static Button ActionButton(string text, bool primary = false) =>
        primary ? PrimaryButton(text) : OutlinedButton(text);

    private static Button Styled(Button button)
    {
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Padding = new Thickness(20, 14);
        button.CornerRadius = new CornerRadius(ControlRadius);
        button.FontSize = 14;
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property == InputElement.IsEnabledProperty)
                button.Opacity = button.IsEnabled ? 1 : 0.4;
        };
        return button;
    }
}
