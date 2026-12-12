using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using System;
using System.Collections.Generic;
using System.Linq;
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
    public const string PrimaryHover = "#CBBEFF";
    public const string PrimaryPressed = "#A593F2";
    public const string PrimaryBright = "#D6CCFF";
    public const string ContainerStrong = "#39314F";
    // Desktop é enxuto; Android mantém alvos de toque maiores.
    private static readonly bool Touch = OperatingSystem.IsAndroid();
    public static readonly double CardRadius = Touch ? 14 : 12;
    public static readonly double ControlRadius = Touch ? 10 : 8;
    public static readonly double CompactGap = 8;
    public static readonly double SectionGap = Touch ? 14 : 12;
    public static readonly double CardPadding = Touch ? 18 : 18;
    public static readonly double PageGap = Touch ? 18 : 18;
    public static readonly double GridGap = 14;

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
            case "list":
                Line("M9 6 L20 6 M9 12 L20 12 M9 18 L20 18 M4.5 6 L4.51 6 M4.5 12 L4.51 12 M4.5 18 L4.51 18");
                break;
            case "settings":
                Line("M18.68 10.27 L21.09 10.56 L21.09 13.44 L18.68 13.73 L17.95 15.50 L19.44 17.41 L17.41 19.44 L15.50 17.95 L13.73 18.68 L13.44 21.09 L10.56 21.09 L10.27 18.68 L8.50 17.95 L6.59 19.44 L4.56 17.41 L6.05 15.50 L5.32 13.73 L2.91 13.44 L2.91 10.56 L5.32 10.27 L6.05 8.50 L4.56 6.59 L6.59 4.56 L8.50 6.05 L10.27 5.32 L10.56 2.91 L13.44 2.91 L13.73 5.32 L15.50 6.05 L17.41 4.56 L19.44 6.59 L17.95 8.50 Z M15 12 A3 3 0 1 1 9 12 A3 3 0 1 1 15 12");
                break;
            case "about":
                Line("M7 3 L17 3 A4 4 0 0 1 21 7 L21 17 A4 4 0 0 1 17 21 L7 21 A4 4 0 0 1 3 17 L3 7 A4 4 0 0 1 7 3 Z M12 11 L12 16.5");
                grid.Children.Add(new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 2, Height = 2, Fill = Brush(color),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 6.5, 0, 0)
                });
                break;
            case "back":
                Line("M19 12 L5 12 M11 6 L5 12 L11 18");
                break;
            case "check":
                Line("M5 12.5 L10 17.5 L19 7");
                break;
            case "alert":
                Line("M12 4 L21 19 L3 19 Z M12 10 L12 14");
                Line("M12 16.8 L12 16.81");
                break;
            case "block":
                Line("M12 3 A9 9 0 1 1 12 21 A9 9 0 1 1 12 3 M6 6 L18 18");
                break;
            case "trash":
                Line("M4 7 L20 7 M9 7 L9 4 L15 4 L15 7 M6 7 L7 20 L17 20 L18 7 M10 11 L10 16 M14 11 L14 16");
                break;
            case "chevron_down":
                Line("M6 9 L12 15 L18 9");
                break;
            case "chevron_up":
                Line("M6 15 L12 9 L18 15");
                break;
            case "open_in_new":
                Line("M7 17 L17 7 M8.5 7 L17 7 L17 15.5");
                break;
        }
        return new Viewbox { Width = size, Height = size, Child = grid, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    // As constantes acima são as chaves estáveis dos papéis de cor (valores do tema Lilás).
    // Cada tema fornece o valor real de cada papel; os pincéis são compartilhados e mutáveis,
    // então trocar de tema repinta a interface inteira na hora.
    private static readonly (string Name, string Key)[] Tokens =
    {
        (nameof(Background), Background), (nameof(Surface), Surface), (nameof(SurfaceElevated), SurfaceElevated),
        (nameof(Outline), Outline), (nameof(Primary), Primary), (nameof(PrimaryContainer), PrimaryContainer),
        (nameof(OnPrimary), OnPrimary), (nameof(Success), Success), (nameof(Warning), Warning), (nameof(Error), Error),
        (nameof(TextPrimary), TextPrimary), (nameof(TextSecondary), TextSecondary), (nameof(TextDisabled), TextDisabled),
        (nameof(PrimaryHover), PrimaryHover), (nameof(PrimaryPressed), PrimaryPressed),
        (nameof(PrimaryBright), PrimaryBright), (nameof(ContainerStrong), ContainerStrong)
    };

    public sealed record ThemeInfo(string Id, string Name, IReadOnlyDictionary<string, string> Colors);

    public static readonly IReadOnlyList<ThemeInfo> Themes = new[]
    {
        new ThemeInfo("dark", "Escuro", Tokens.ToDictionary(t => t.Key, t => t.Key)),
        new ThemeInfo("night", "Noite", new Dictionary<string, string>
        {
            [Background] = "#06090D", [Surface] = "#0D1218", [SurfaceElevated] = "#141A22", [Outline] = "#222B36",
            [Primary] = "#B9A7FF", [PrimaryContainer] = "#211D32", [OnPrimary] = "#1A1033",
            [Success] = "#71D6A3", [Warning] = "#FFCC80", [Error] = "#FF8A8A",
            [TextPrimary] = "#F5F7FA", [TextSecondary] = "#A3ADBC", [TextDisabled] = "#606A7A",
            [PrimaryHover] = "#CBBEFF", [PrimaryPressed] = "#A593F2", [PrimaryBright] = "#D6CCFF", [ContainerStrong] = "#322B47"
        })
    };

    private static readonly string PreferencePath = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OrbisExtract", "theme.txt");
    private static readonly Dictionary<string, SolidColorBrush> Live = new();
    private static readonly Dictionary<string, IBrush> Literal = new();

    public static ThemeInfo Current { get; private set; } = Load();
    public static event Action? Changed;

    /// <summary>Cor de papel com transparência, para fundos tonais (selos, avisos).</summary>
    public static IBrush Tint(string key, double opacity) =>
        new SolidColorBrush(Color.Parse(Current.Colors.TryGetValue(key, out var hex) ? hex : key), opacity);

    /// <summary>Marca do app (anel lilás) embutida; nulo se o recurso não existir nesta plataforma.</summary>
    public static Avalonia.Media.Imaging.Bitmap? AppIcon()
    {
        foreach (var assembly in new[] { "OrbisExtract.App", "OrbisExtract.App.Android" })
        {
            try
            {
                using var stream = Avalonia.Platform.AssetLoader.Open(new Uri($"avares://{assembly}/Assets/AppIcon.png"));
                return new Avalonia.Media.Imaging.Bitmap(stream);
            }
            catch (Exception) { }
        }
        return null;
    }

    public static IBrush Brush(string key)
    {
        if (Live.TryGetValue(key, out var live)) return live;
        if (Current.Colors.TryGetValue(key, out var hex))
            return Live[key] = new SolidColorBrush(Color.Parse(hex));
        if (!Literal.TryGetValue(key, out var brush))
            Literal[key] = brush = new SolidColorBrush(Color.Parse(key)).ToImmutable();
        return brush;
    }

    private const string SystemFonts = "Segoe UI, Microsoft YaHei UI, Yu Gothic UI, Malgun Gothic, Noto Sans, sans-serif";

    /// <summary>
    /// Familjen Grotesk cobre só o alfabeto latino. Para japonês, chinês e coreano o app leva fontes
    /// reduzidas aos caracteres que usa, porque o Android não escolhe sozinho uma fonte CJK para o texto
    /// do app. A ordem muda com o idioma, para os ideogramas comuns saírem com o desenho da língua certa.
    /// </summary>
    public static void ApplyFont(string languageCode)
    {
        if (Application.Current is not { } app) return;
        string[] order = languageCode switch
        {
            "zh" => ["SC", "JA", "KO"],
            "ko" => ["KO", "JA", "SC"],
            _ => ["JA", "SC", "KO"],
        };
        var stack = "avares://OrbisExtract.App/Assets/Fonts#Familjen Grotesk, " + string.Join(", ", order.Select(code => $"avares://OrbisExtract.App/Assets/Fonts#Orbis Sans {code}")) + ", " + SystemFonts;
        var family = FontFamily.Parse(stack);
        app.Resources["AppFont"] = family;
        app.Resources["ContentControlThemeFontFamily"] = family;
    }

    public static void Apply(string id, bool persist = true)
    {
        var theme = Themes.FirstOrDefault(t => t.Id == id) ?? Themes[0];
        if (theme == Current && persist) return;
        Current = theme;
        foreach (var (key, brush) in Live) brush.Color = Color.Parse(theme.Colors[key]);
        SyncResources();
        if (persist)
        {
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PreferencePath)!);
                System.IO.File.WriteAllText(PreferencePath, theme.Id);
            }
            catch (System.IO.IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        Changed?.Invoke();
    }

    /// <summary>Publica os pincéis vivos como recursos "OE.*" e repinta os estilos de ComboBox do App.axaml.</summary>
    public static void SyncResources()
    {
        var app = Application.Current;
        if (app is null) return;
        foreach (var (name, key) in Tokens)
        {
            var color = Color.Parse(Current.Colors[key]);
            if (app.Resources.TryGetResource("OE." + name, null, out var res) && res is SolidColorBrush resource)
                resource.Color = color;
        }
        var combo = new Dictionary<string, string>
        {
            ["ComboBoxDropDownBackground"] = SurfaceElevated, ["ComboBoxDropDownBorderBrush"] = Outline,
            ["ComboBoxDropDownGlyphForeground"] = Primary, ["ComboBoxBackgroundPointerOver"] = SurfaceElevated,
            ["ComboBoxBorderBrushPointerOver"] = Primary, ["ComboBoxItemForeground"] = TextPrimary,
            ["ComboBoxItemBackgroundPointerOver"] = Outline, ["ComboBoxItemBackgroundSelected"] = PrimaryContainer,
            ["ComboBoxItemBackgroundSelectedPointerOver"] = ContainerStrong, ["ComboBoxItemForegroundSelected"] = Primary
        };
        foreach (var style in app.Styles.OfType<Style>())
            foreach (var (resourceKey, token) in combo)
                if (style.Resources.TryGetResource(resourceKey, null, out var value) && value is SolidColorBrush brush)
                    brush.Color = Color.Parse(Current.Colors[token]);
    }

    private static ThemeInfo Load()
    {
        try
        {
            var id = System.IO.File.ReadAllText(PreferencePath).Trim();
            return Themes.FirstOrDefault(t => t.Id == id) ?? Themes[0];
        }
        catch (System.IO.IOException) { return Themes[0]; }
        catch (UnauthorizedAccessException) { return Themes[0]; }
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

    public static Border Card(Control child, double? padding = null) => new()
    {
        Background = Brush(Surface),
        BorderBrush = Brush(Outline),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(CardRadius),
        Padding = new Thickness(padding ?? CardPadding),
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
        BorderThickness = new Thickness(0),
        FontWeight = FontWeight.SemiBold
    }, "primary");

    public static Button OutlinedButton(string text) => Styled(new Button
    {
        Content = text,
        BorderThickness = new Thickness(1)
    }, "outlined");

    public static Button ActionButton(string text, bool primary = false) =>
        primary ? PrimaryButton(text) : OutlinedButton(text);

    private static Button Styled(Button button, string kind)
    {
        button.Classes.Add(kind);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Padding = Touch ? new Thickness(18, 13) : new Thickness(14, 9);
        button.CornerRadius = new CornerRadius(ControlRadius);
        button.FontSize = Touch ? 14 : 13;
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property == InputElement.IsEnabledProperty)
                button.Opacity = button.IsEnabled ? 1 : 0.4;
        };
        return button;
    }
}
