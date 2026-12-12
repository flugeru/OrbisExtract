using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.Platform;
using Avalonia.Markup.Xaml;
using OrbisExtract.App.Views;
using OrbisExtract.App.Localization;

namespace OrbisExtract.App;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref uint value, int valueSize);

    // Desktop-only custom title bar without the native gray Windows border.
    private static Window CreateDesktopWindow(Control content)
    {
        var window = new Window
        {
            Title = "OrbisExtract",
            Width = 1000,
            Height = 700,
            MinWidth = 360,
            MinHeight = 520,
            Background = UiTheme.Brush(UiTheme.Background),
            // Keep native resize/Snap styles, but draw into the top frame instead
            // of leaving its gray non-client strip above our custom title bar.
            Opacity = 0, // aparece só depois de ajustada ao tamanho da tela
            WindowDecorations = WindowDecorations.BorderOnly,
            ExtendClientAreaToDecorationsHint = OperatingSystem.IsWindows()
        };

        // Windows 11: suppress the DWM accent/border without removing the
        // native window styles used by Win+Arrow and snap arrangements.
        window.Opened += (_, _) =>
        {
            if (!OperatingSystem.IsWindows())
                return;

            var handle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle == IntPtr.Zero)
                return;

            const int dwmwaBorderColor = 34;
            const uint dwmColorNone = 0xFFFFFFFE;
            uint color = dwmColorNone;
            _ = DwmSetWindowAttribute(handle, dwmwaBorderColor, ref color, sizeof(uint));
        };
        window.Opened += (_, _) => Dispatcher.UIThread.Post(() => FitToScreen(window, content), DispatcherPriority.Loaded);
        var minimize = TitleButton("─", "Minimizar");
        var maximize = TitleButton("□", "Maximizar ou restaurar");
        var close = TitleButton("×", "Fechar", true);
        minimize.Click += (_, _) => window.WindowState = WindowState.Minimized;
        maximize.Click += (_, _) => window.WindowState =
            window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        close.Click += (_, _) => window.Close();

        void UpdateMaximizeGlyph() =>
            maximize.Content = window.WindowState == WindowState.Maximized ? "❐" : "□";
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.WindowStateProperty)
                UpdateMaximizeGlyph();
        };

        var title = new TextBlock
        {
            Text = "OrbisExtract",
            FontSize = 13,
            Foreground = UiTheme.Brush(UiTheme.TextSecondary),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0)
        };
        title.Margin = new Thickness(0);
        var titleContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://OrbisExtract.App/Assets/AppIcon.png"));
            titleContent.Children.Add(new Image
            {
                Source = new Bitmap(stream),
                Width = 18,
                Height = 18,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        catch (Exception) { }
        titleContent.Children.Add(title);
        var dragArea = new Border
        {
            Background = Brushes.Transparent,
            Child = titleContent
        };
        dragArea.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(dragArea).Properties.IsLeftButtonPressed)
                return;
            if (e.ClickCount == 2)
            {
                window.WindowState = window.WindowState == WindowState.Maximized
                    ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                window.BeginMoveDrag(e);
            }
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { minimize, maximize, close }
        };
        var titleBar = new Grid
        {
            Height = 40,
            Background = UiTheme.Brush(UiTheme.Background),
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };
        titleBar.Children.Add(dragArea);
        Grid.SetColumn(buttons, 1);
        titleBar.Children.Add(buttons);

        var layout = new Grid { RowDefinitions = new RowDefinitions("40,*"), Background = UiTheme.Brush(UiTheme.Background) };
        layout.Children.Add(titleBar);
        Grid.SetRow(content, 1);
        layout.Children.Add(content);
        // Keep explicit resize targets inside the custom client area.
        var resizeLayer = new Grid
        {
            RowDefinitions = new RowDefinitions("5,*,5"),
            ColumnDefinitions = new ColumnDefinitions("8,*,8"),
            IsHitTestVisible = true
        };
        Border AddResizeHandle(int row, int column, WindowEdge edge, StandardCursorType cursorType,
            bool horizontal)
        {
            var handle = new Border
            {
                Background = Brushes.Transparent,
                Cursor = new Cursor(cursorType),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            handle.PointerPressed += (_, e) =>
            {
                if (window.WindowState != WindowState.Normal ||
                    !e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed)
                    return;
                window.BeginResizeDrag(edge, e);
                e.Handled = true;
            };
            Grid.SetRow(handle, row);
            Grid.SetColumn(handle, column);
            resizeLayer.Children.Add(handle);
            return handle;
        }
        AddResizeHandle(0, 0, WindowEdge.NorthWest, StandardCursorType.TopLeftCorner, true);
        // As bordas nunca cobrem a barra de título: antes, os 12 px de cima engoliam o clique dos botões.
        AddResizeHandle(0, 1, WindowEdge.North, StandardCursorType.TopSide, true).Margin = new Thickness(0, 0, 3 * 46, 0);
        AddResizeHandle(1, 0, WindowEdge.West, StandardCursorType.LeftSide, false).Margin = new Thickness(0, 40, 0, 0);
        AddResizeHandle(1, 2, WindowEdge.East, StandardCursorType.RightSide, false).Margin = new Thickness(0, 40, 0, 0);
        AddResizeHandle(2, 0, WindowEdge.SouthWest, StandardCursorType.BottomLeftCorner, true);
        AddResizeHandle(2, 1, WindowEdge.South, StandardCursorType.BottomSide, true);
        AddResizeHandle(2, 2, WindowEdge.SouthEast, StandardCursorType.BottomRightCorner, true);
        resizeLayer.IsVisible = window.WindowState == WindowState.Normal;
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.WindowStateProperty)
                resizeLayer.IsVisible = window.WindowState == WindowState.Normal;
        };
        var root = new Grid();
        root.Children.Add(layout);
        root.Children.Add(resizeLayer);
        window.Content = root;
        return window;
    }

    /// <summary>
    /// Na primeira abertura, dimensiona a janela para mostrar a tela inicial inteira dentro da área
    /// útil do monitor; se nem assim couber, abre maximizada.
    /// </summary>
    private static void FitToScreen(Window window, Control content)
    {
        try
        {
            var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
            if (screen is null || content is not MainView view) return;
            var scale = screen.Scaling;
            var work = screen.WorkingArea;
            var availableWidth = work.Width / scale;
            var availableHeight = work.Height / scale;
            const double titleBar = 40, breathing = 16;
            var width = Math.Min(1200, availableWidth - 48);
            if (width < 900)
            {
                window.WindowState = WindowState.Maximized;
                return;
            }
            var needed = view.MeasurePreferredHeight(width) + titleBar + breathing;
            if (needed > availableHeight)
            {
                window.WindowState = WindowState.Maximized;
                return;
            }
            window.Width = width;
            window.Height = Math.Max(needed, window.MinHeight);
            window.Position = new PixelPoint(
                work.X + (int)((work.Width - width * scale) / 2),
                work.Y + (int)((work.Height - window.Height * scale) / 2));
        }
        finally
        {
            window.Opacity = 1;
            if (content is MainView introView) introView.PlayIntro();
        }
    }

    private static Button TitleButton(string glyph, string tooltip, bool isClose = false)
    {
        var button = new Button
        {
            Content = glyph,
            Width = 46,
            Height = 40,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = UiTheme.Brush(UiTheme.TextSecondary),
            FontSize = 17,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(button, tooltip);
        void Localize()
        {
            var text = AppLanguage.Text(tooltip);
            ToolTip.SetTip(button, text);
            AutomationProperties.SetName(button, text);
        }
        Localize();
        button.AttachedToVisualTree += (_, _) => { AppLanguage.Changed += Localize; Localize(); };
        button.DetachedFromVisualTree += (_, _) => AppLanguage.Changed -= Localize;
        button.PointerEntered += (_, _) =>
        {
            button.Background = UiTheme.Brush(isClose ? "#C23B52" : UiTheme.SurfaceElevated);
            button.Foreground = UiTheme.Brush(UiTheme.TextPrimary);
        };
        button.PointerExited += (_, _) =>
        {
            button.Background = Brushes.Transparent;
            button.Foreground = UiTheme.Brush(UiTheme.TextSecondary);
        };
        return button;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        UiTheme.Apply(UiTheme.Current.Id, persist: false);
        UiTheme.ApplyFont(Localization.AppLanguage.Code);
        try
        {
            var mainView = new MainView();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = CreateDesktopWindow(mainView);
            }
            else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            {
                singleView.MainView = mainView;
            }
        }
        catch (Exception ex)
        {
            // Never leave a blank screen if the UI fails during startup.
            Debug.WriteLine($"[OrbisExtract startup] {ex}");
            var errorView = new ScrollViewer
            {
                Content = new StackPanel
                {
                    Spacing = 12,
                    Margin = new Thickness(20),
                    Children =
                    {
                        new TextBlock
                        {
                            Text = AppLanguage.Text("OrbisExtract não conseguiu iniciar a interface"),
                            FontSize = 22,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = Brushes.White,
                            TextWrapping = TextWrapping.Wrap
                        },
                        new TextBlock
                        {
                            Text = ex.ToString(),
                            FontSize = 13,
                            Foreground = Brushes.OrangeRed,
                            TextWrapping = TextWrapping.Wrap
                        }
                    }
                },
                Background = new SolidColorBrush(Color.Parse("#0B0F14"))
            };

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new Window
                {
                    Title = AppLanguage.Text("OrbisExtract — erro de inicialização"),
                    Width = 800,
                    Height = 600,
                    Content = errorView
                };
            }
            else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            {
                singleView.MainView = errorView;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
