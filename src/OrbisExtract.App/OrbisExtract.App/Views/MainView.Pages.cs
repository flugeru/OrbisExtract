using OrbisExtract.App.Shared;
using Avalonia.Interactivity;
using System;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using OrbisExtract.App.Localization;
using OrbisExtract.App.Updates;
using Button = Avalonia.Controls.Button;

namespace OrbisExtract.App.Views;

public sealed partial class MainView
{
    private enum Screen { Main, History, Settings }

    private Screen _screen = Screen.Main;
    private Control _historyPage = null!;
    private Control _settingsPage = null!;
    private ScrollViewer _historyScroll = null!;
    private ScrollViewer _settingsScroll = null!;
    private readonly StackPanel _historyList = new() { Spacing = 10 };
    private readonly WrapPanel _historyStats = new();
    private Button _clearHistory = null!;
    private bool _clearArmed;
    private DispatcherTimer? _clearTimer;

    private static double PageWidth => 1008;
    private static Thickness PagePadding => OperatingSystem.IsAndroid() ? new Thickness(16, 0) : new Thickness(24, 0);

    public double MeasurePreferredHeight(double width)
    {
        ApplyContentLayout(width);
        if (_mainPage.Content is not Control content) return 0;
        content.Measure(new Size(width, double.PositiveInfinity));
        return content.DesiredSize.Height;
    }


    private void Navigate(Screen screen)
    {
        _screen = screen;
        _mainPage.IsVisible = screen == Screen.Main;
        _historyPage.IsVisible = screen == Screen.History;
        _settingsPage.IsVisible = screen == Screen.Settings;
        Motion.Enter(screen == Screen.Main ? _mainPage : screen == Screen.History ? _historyPage : _settingsPage, 0, 10, 220);
        if (screen == Screen.History)
        {
            DisarmClear();
            RefreshHistory();
            _historyScroll.Offset = default;
            _historyPage.Focus();
        }
        else if (screen == Screen.Settings)
        {
            _settingsScroll.Offset = default;
            _settingsPage.Focus();
        }
        else
        {
            _mainPage.Focus();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !OperatingSystem.IsAndroid() && _screen != Screen.Main && !_updateOverlay.IsVisible)
        {
            Navigate(Screen.Main);
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        BackNavigation.Handler = HandleBack;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (BackNavigation.Handler == HandleBack) BackNavigation.Handler = null;
        base.OnDetachedFromVisualTree(e);
    }

    private bool HandleBack()
    {
        if (_standaloneUpdateOverlay.IsVisible) { _standaloneUpdateDecision?.TrySetResult(false); return true; }
        if (_updateOverlay.IsVisible) { _updateOverlay.IsVisible = false; return true; }
        if (_screen != Screen.Main) { Navigate(Screen.Main); return true; }
        return false;
    }

    private Grid BuildPage(string title, string subtitle, Control body, out ScrollViewer scroll, Control? trailing = null)
    {
        var android = OperatingSystem.IsAndroid();
        var back = IconButton("back", "Voltar");
        back.Click += (_, _) => Navigate(Screen.Main);
        var titles = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                UiTheme.Text(title, android ? 22 : 24, UiTheme.TextPrimary, FontWeight.SemiBold),
                UiTheme.Text(subtitle, 13, UiTheme.TextSecondary)
            }
        };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
        header.Children.Add(back);
        Grid.SetColumn(titles, 1);
        header.Children.Add(titles);
        if (trailing is not null)
        {
            trailing.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(trailing, 2);
            header.Children.Add(trailing);
        }
        var headerBar = new Border
        {
            Padding = new Thickness(0, android ? 12 : 18, 0, 14),
            BorderBrush = UiTheme.Brush(UiTheme.Outline),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new Border { MaxWidth = PageWidth, Padding = PagePadding, Child = header }
        };
        scroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = new Border
            {
                MaxWidth = PageWidth,
                Padding = PagePadding,
                Child = new Border { Padding = new Thickness(0, 20, 0, android ? 24 : 32), Child = body }
            }
        };
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Background = UiTheme.Brush(UiTheme.Background),
            IsVisible = false,
            Focusable = true
        };
        root.Children.Add(headerBar);
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        return root;
    }


    private Control CreateHistoryPage()
    {
        _clearHistory = UiTheme.OutlinedButton("Limpar registro");
        _clearHistory.HorizontalAlignment = HorizontalAlignment.Right;
        _clearHistory.IsVisible = false;
        _clearHistory.Click += (_, _) =>
        {
            if (!_clearArmed)
            {
                _clearArmed = true;
                _clearHistory.Content = AppLanguage.Text("Confirmar limpeza");
                _clearHistory.Foreground = UiTheme.Brush(UiTheme.Error);
                _clearTimer?.Stop();
                _clearTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                _clearTimer.Tick += (_, _) => DisarmClear();
                _clearTimer.Start();
                return;
            }
            DisarmClear();
            ExtractionHistory.Clear();
            RefreshHistory();
        };
        var body = new StackPanel { Spacing = 16, Children = { _historyStats, _historyList } };
        var page = BuildPage("Registro de extrações", "Relatórios locais por pacote PKG", body, out _historyScroll, _clearHistory);
        return page;
    }

    private void DisarmClear()
    {
        _clearTimer?.Stop();
        _clearTimer = null;
        _clearArmed = false;
        _clearHistory.Content = AppLanguage.Text("Limpar registro");
        _clearHistory.Foreground = UiTheme.Brush(UiTheme.Primary);
    }

    private void RefreshHistory()
    {
        _historyList.Children.Clear();
        _historyStats.Children.Clear();
        var entries = ExtractionHistory.Load();
        _clearHistory.IsVisible = entries.Count > 0;
        if (entries.Count == 0)
        {
            _historyList.Children.Add(EmptyHistory());
            return;
        }

        var completed = entries.Count(entry => entry.Result == "Concluído");
        var failed = entries.Count(entry => entry.Result is "Concluído com falhas" or "Falha na extração");
        var cancelled = entries.Count(entry => entry.Result == "Cancelado");
        AddStat(entries.Count, "extrações", UiTheme.TextPrimary);
        if (completed > 0) AddStat(completed, "concluídas", UiTheme.Success);
        if (failed > 0) AddStat(failed, "com falhas", UiTheme.Warning);
        if (cancelled > 0) AddStat(cancelled, "canceladas", UiTheme.TextSecondary);

        var index = 0;
        foreach (var entry in entries)
        {
            var card = CreateHistoryCard(entry);
            _historyList.Children.Add(card);
            if (index < 8) Motion.Enter(card, 40 + index * 35, 8, 240);
            index++;
        }
    }

    private void AddStat(int count, string label, string color)
    {
        var chip = UiTheme.Chip($"{count}  {AppLanguage.Text(label)}");
        if (chip.Child is TextBlock text) text.Foreground = UiTheme.Brush(color);
        _historyStats.Children.Add(chip);
    }

    private static Control EmptyHistory()
    {
        var icon = UiTheme.Icon("list", 40, UiTheme.TextDisabled);
        return new StackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 56, 0, 0),
            Children =
            {
                icon,
                CenteredText(AppLanguage.Text("Nenhuma extração registrada."), 16, UiTheme.TextPrimary, FontWeight.Medium),
                CenteredText(AppLanguage.Text("As extrações concluídas, canceladas ou com falhas aparecem aqui."), 13, UiTheme.TextSecondary)
            }
        };
    }

    private static TextBlock CenteredText(string text, double size, string color, FontWeight weight = FontWeight.Normal)
    {
        var block = UiTheme.Text(text, size, color, weight);
        block.TextAlignment = TextAlignment.Center;
        block.HorizontalAlignment = HorizontalAlignment.Center;
        return block;
    }

    private static Control CreateHistoryCard(ExtractionHistoryEntry entry)
    {
        var (accent, icon) = entry.Result switch
        {
            "Concluído" => (UiTheme.Success, "check"),
            "Cancelado" => (UiTheme.TextSecondary, "block"),
            _ => (UiTheme.Warning, "alert")
        };
        var badge = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = UiTheme.Tint(accent, 0.16),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiTheme.Icon(icon, 18, accent)
        };

        var title = UiTheme.Text(entry.PackageName, 15, UiTheme.TextPrimary, FontWeight.SemiBold);
        title.TextWrapping = TextWrapping.Wrap;
        var result = UiTheme.Text(AppLanguage.Text(entry.Result), 12, accent, FontWeight.SemiBold);
        var meta = UiTheme.Text(
            $"·  {entry.StartedAt.ToLocalTime():dd/MM/yyyy HH:mm}  ·  {TimeSpan.FromSeconds(entry.ElapsedSeconds):hh\\:mm\\:ss}  ·  " +
            $"{entry.Files:N0} {AppLanguage.Text("arquivos")}  ·  {entry.Bytes / 1024d / 1024d:N1} MiB",
            12, UiTheme.TextSecondary);
        var metaRow = new WrapPanel { Orientation = Orientation.Horizontal };
        result.Margin = new Thickness(0, 0, 6, 0);
        metaRow.Children.Add(result);
        metaRow.Children.Add(meta);
        var destination = UiTheme.Text($"{AppLanguage.Text("Destino:")} {entry.Destination}", 12, UiTheme.TextDisabled);
        destination.TextWrapping = TextWrapping.Wrap;

        var report = new StackPanel { Spacing = 0 };
        foreach (var item in entry.Events)
        {
            var split = item.IndexOf("  ", StringComparison.Ordinal);
            var time = split > 0 ? item[..split] : "";
            var message = split > 0 ? item[(split + 2)..] : item;
            report.Children.Add(BuildLogRow(time, message, out _));
        }
        var reportBox = new Border
        {
            IsVisible = false,
            Background = UiTheme.Brush(UiTheme.Background),
            BorderBrush = UiTheme.Brush(UiTheme.Outline),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(UiTheme.ControlRadius),
            Padding = new Thickness(10, 8),
            Margin = new Thickness(0, 12, 0, 0),
            Child = report
        };

        var toggle = IconButton("chevron_down", "Ver relatório");
        toggle.VerticalAlignment = VerticalAlignment.Top;
        toggle.Click += (_, _) =>
        {
            reportBox.IsVisible = !reportBox.IsVisible;
            if (reportBox.IsVisible) Motion.Enter(reportBox, 0, -4, 200);
            toggle.Content = UiTheme.Icon(reportBox.IsVisible ? "chevron_up" : "chevron_down", 22, UiTheme.TextSecondary);
            var label = AppLanguage.Text(reportBox.IsVisible ? "Ocultar relatório" : "Ver relatório");
            ToolTip.SetTip(toggle, label);
            Avalonia.Automation.AutomationProperties.SetName(toggle, label);
        };
        if (entry.Events.Count == 0) toggle.IsVisible = false;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        grid.Children.Add(badge);
        var text = new StackPanel { Spacing = 3, Children = { title, metaRow, destination } };
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        Grid.SetColumn(toggle, 2);
        grid.Children.Add(toggle);
        return UiTheme.Card(new StackPanel { Children = { grid, reportBox } });
    }


    private Control CreateSettingsPage()
    {
        var left = new StackPanel
        {
            Spacing = UiTheme.GridGap,
            Children =
            {
                SettingsCard("Idioma", CreateLanguageOptions()),
                SettingsCard("Tema", CreateThemeOptions()),
                SettingsCard("Como funciona a extração", CreateExtractionInfo())
            }
        };
        var right = CreateAboutCard();
        var grid = new Grid { ColumnSpacing = UiTheme.GridGap, RowSpacing = UiTheme.GridGap };
        grid.Children.Add(left);
        grid.Children.Add(right);
        void Arrange(double width)
        {
            var wide = width >= 760;
            grid.ColumnDefinitions = new ColumnDefinitions(wide ? "*,*" : "*");
            grid.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
            Grid.SetColumn(left, 0);
            Grid.SetRow(left, 0);
            Grid.SetColumn(right, wide ? 1 : 0);
            Grid.SetRow(right, wide ? 0 : 1);
        }
        Arrange(1000);
        grid.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
        return BuildPage("Configurações", "Idioma, tema e informações do OrbisExtract.", grid, out _settingsScroll);
    }

    private static Control CreateExtractionInfo()
    {
        Control Row(string size, double ratio, string time)
        {
            var bar = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions
                {
                    new ColumnDefinition(ratio, GridUnitType.Star),
                    new ColumnDefinition(1 - ratio, GridUnitType.Star)
                },
                VerticalAlignment = VerticalAlignment.Center
            };
            bar.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = UiTheme.Brush(UiTheme.Progress) });
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("56,*,64"), ColumnSpacing = 12 };
            row.Children.Add(UiTheme.Text(size, 13, UiTheme.TextPrimary));
            Grid.SetColumn(bar, 1);
            row.Children.Add(bar);
            var label = UiTheme.Text(time, 13, UiTheme.TextSecondary);
            label.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(label, 2);
            row.Children.Add(label);
            return row;
        }
        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                UiTheme.Text("O OrbisExtract lê o PKG e grava cada arquivo do jogo na pasta de destino, direto no seu aparelho.", 13, UiTheme.TextSecondary),
                UiTheme.Text("Jogos maiores levam mais tempo, na mesma proporção do tamanho.", 13, UiTheme.TextSecondary),
                UiTheme.Text("Extrações em segundo plano demoram um pouco mais. Para o ritmo máximo, deixe o aplicativo aberto na tela.", 13, UiTheme.TextSecondary),
                UiTheme.Text("Referência em um celular recente, com o aplicativo aberto. O tempo varia conforme o armazenamento.", 12, UiTheme.TextSecondary),
                Row("5 GB", 5 / 47.0, "~2 min"),
                Row("20 GB", 20 / 47.0, "~9 min"),
                Row("47 GB", 1, "~21 min")
            }
        };
    }

    private static Border SettingsCard(string title, Control content) => UiTheme.Card(new StackPanel
    {
        Spacing = UiTheme.SectionGap,
        Children = { UiTheme.Text(title, 16, UiTheme.TextPrimary, FontWeight.SemiBold), content }
    });

    private Control CreateLanguageOptions()
    {
        Button Choice(string mode, string label)
        {
            var name = UiTheme.Text(label, 14);
            var check = UiTheme.Icon("check", 18, UiTheme.Primary);
            var choice = ChoiceButton(name, check, null);
            _languageChoices[choice] = (mode, label, name, check);
            choice.Click += (_, _) =>
            {
                try { AppLanguage.SetMode(mode); }
                catch (Exception ex) { ShowBanner(ex.Message, UiTheme.Warning); }
            };
            return choice;
        }

        var options = new StackPanel { Spacing = 8 };
        options.Children.Add(Choice("system", "Automático (sistema)"));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, RowSpacing = 8 };
        var languages = AppLanguage.Languages;
        grid.RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", (languages.Count + 1) / 2)));
        for (var i = 0; i < languages.Count; i++)
        {
            var choice = Choice(languages[i].Code, languages[i].Name);
            Grid.SetColumn(choice, i % 2);
            Grid.SetRow(choice, i / 2);
            grid.Children.Add(choice);
        }
        options.Children.Add(grid);
        return options;
    }

    private StackPanel CreateThemeOptions()
    {
        var options = new StackPanel { Spacing = 8 };
        foreach (var theme in UiTheme.Themes)
        {
            var name = UiTheme.Text(theme.Name, 14);
            var check = UiTheme.Icon("check", 18, UiTheme.Primary);
            var choice = ChoiceButton(name, check, null);
            _themeChoices[choice] = (theme.Id, theme.Name, name, check);
            choice.Click += (_, _) =>
            {
                if (UiTheme.Current.Id == theme.Id) return;
                Motion.Settle(this, 0.7, 260);
                UiTheme.Apply(theme.Id);
            };
            options.Children.Add(choice);
        }
        UiTheme.Changed += RefreshThemeChoices;
        return options;
    }

    private static Button ChoiceButton(TextBlock name, Control check, Control? leading)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = leading is null ? 0 : 12 };
        if (leading is not null) row.Children.Add(leading);
        Grid.SetColumn(name, 1);
        row.Children.Add(name);
        Grid.SetColumn(check, 2);
        row.Children.Add(check);
        var choice = UiTheme.OutlinedButton("");
        choice.Content = row;
        choice.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        choice.Padding = new Thickness(14, 11);
        return choice;
    }

    private Control CreateAboutCard()
    {
        _aboutChangelog = UiTheme.Text("• Novo visual, telas próprias de registro e configurações, medidor de desempenho e 12 idiomas.", 13, UiTheme.TextSecondary);
        _aboutChangelog.TextWrapping = TextWrapping.Wrap;
        _repositoryError = UiTheme.Text("", 13, UiTheme.Error);
        _repositoryError.IsVisible = false;

        var identity = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 14 };
        if (UiTheme.AppIcon() is { } bitmap)
            identity.Children.Add(new Image { Source = bitmap, Width = 44, Height = 44, VerticalAlignment = VerticalAlignment.Center });
        else
            identity.ColumnDefinitions[0].Width = new GridLength(0);
        var names = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                UiTheme.Text("OrbisExtract", 18, UiTheme.TextPrimary, FontWeight.SemiBold),
                UiTheme.Text($"Versão {UpdateChecker.CurrentVersion}", 13, UiTheme.TextSecondary)
            }
        };
        Grid.SetColumn(names, 1);
        identity.Children.Add(names);

        var license = UiTheme.Text(AppLicense.Current, 12, UiTheme.TextSecondary);
        _dynamicLabels[license] = () => AppLicense.Current;
        var licenseBox = new Border
        {
            Background = UiTheme.Brush(UiTheme.Background),
            BorderBrush = UiTheme.Brush(UiTheme.Outline),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(UiTheme.ControlRadius),
            Padding = new Thickness(12, 10),
            Child = license
        };
        var showLicense = UiTheme.OutlinedButton("Mostrar mais");
        showLicense.Click += (_, _) => OpenExternal($"{RepositoryUrl}/blob/main/LICENSE");

        return UiTheme.Card(new StackPanel
        {
            Spacing = UiTheme.SectionGap,
            Children =
            {
                UiTheme.Text("Sobre", 16, UiTheme.TextPrimary, FontWeight.SemiBold),
                identity,
                Divider(),
                LinkRow("Repositório", "github.com/flugeru/OrbisExtract", RepositoryUrl),
                LinkRow("Site do autor", "flugel.dev", SiteUrl),
                Divider(),
                AboutBlock("Atualizações", _aboutChangelog, CreateUpdateButton()),
                Divider(),
                AboutBlock("Licença GPL-3.0", licenseBox, showLicense),
                _repositoryError
            }
        });
    }

    private static Border Divider() => new()
    {
        Height = 1,
        Background = UiTheme.Brush(UiTheme.Outline),
        Margin = new Thickness(0, 2)
    };

    private static StackPanel AboutBlock(string title, params Control[] children)
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(UiTheme.Text(title, 13, UiTheme.TextPrimary, FontWeight.SemiBold));
        foreach (var child in children) stack.Children.Add(child);
        return stack;
    }

    private Button LinkRow(string label, string display, string url)
    {
        var texts = new StackPanel
        {
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                UiTheme.Text(label, 12, UiTheme.TextSecondary),
                UiTheme.Text(display, 14, UiTheme.Primary, FontWeight.Medium)
            }
        };
        var icon = UiTheme.Icon("open_in_new", 18, UiTheme.TextSecondary);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        row.Children.Add(texts);
        Grid.SetColumn(icon, 1);
        row.Children.Add(icon);
        var button = UiTheme.OutlinedButton("");
        button.Content = row;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Padding = new Thickness(14, 10);
        button.Click += (_, _) => OpenExternal(url);
        return button;
    }

    private void OpenExternal(string url)
    {
        try
        {
            if (OperatingSystem.IsAndroid())
                (UpdateChecker.OpenAndroidUrl ?? throw new InvalidOperationException(AppLanguage.Text("Navegador indisponível.")))(url);
            else
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            _repositoryError.IsVisible = false;
        }
        catch (Exception ex)
        {
            SetLocalized(_repositoryError, () => $"{AppLanguage.Text("Não foi possível abrir o link:")} {ex.Message}");
            _repositoryError.IsVisible = true;
        }
    }
}
