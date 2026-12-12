using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Threading;

namespace OrbisExtract.App.Views;

/// <summary>
/// Movimento da interface. Regras: só opacidade e deslocamento curto, curva ease-out forte, entradas de
/// 120 a 260 ms, nada que anime dado que o usuário está lendo, e respeito ao "reduzir animações" do sistema.
/// </summary>
public static class Motion
{
    public static readonly Easing EaseOut = new SplineEasing(0.23, 1, 0.32, 1);

    /// <summary>Falso quando o Windows está com "efeitos de animação" desligado.</summary>
    public static bool Enabled
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return true;
            try { return !SystemParametersInfo(0x1042, 0, out bool on, 0) || on; }
            catch (Exception) { return true; }
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);

    private static void Prepare(Control control, int milliseconds)
    {
        control.Transitions ??= new Transitions();
        var span = TimeSpan.FromMilliseconds(milliseconds);
        for (var i = control.Transitions.Count - 1; i >= 0; i--)
            if (control.Transitions[i] is DoubleTransition { Property: var p } && p == Visual.OpacityProperty
                || control.Transitions[i] is TransformOperationsTransition)
                control.Transitions.RemoveAt(i);
        control.Transitions.Add(new DoubleTransition { Property = Visual.OpacityProperty, Duration = span, Easing = EaseOut });
        control.Transitions.Add(new TransformOperationsTransition { Property = Visual.RenderTransformProperty, Duration = span, Easing = EaseOut });
    }

    private static TransformOperations Shift(double dy) => TransformOperations.Parse($"translateY({dy.ToString(System.Globalization.CultureInfo.InvariantCulture)}px)");

    /// <summary>Aparece subindo alguns pixels. Use logo depois de tornar o controle visível.</summary>
    public static void Enter(Control control, int delay = 0, double dy = 8, int milliseconds = 220)
    {
        if (!Enabled) { control.Opacity = 1; control.RenderTransform = null; return; }
        Prepare(control, milliseconds);
        control.Opacity = 0;
        control.RenderTransform = Shift(dy);
        DispatcherTimer.RunOnce(() =>
        {
            control.Opacity = 1;
            control.RenderTransform = Shift(0);
        }, TimeSpan.FromMilliseconds(24 + delay));
    }

    /// <summary>Só opacidade: para o que não tem de onde vir (imagens, legendas, marcas).</summary>
    public static void Fade(Control control, int delay = 0, int milliseconds = 180) => Enter(control, delay, 0, milliseconds);

    /// <summary>Respiro rápido ao trocar tema ou idioma: o conteúdo clareia de leve em vez de piscar.</summary>
    public static void Settle(Control control, double from = 0.55, int milliseconds = 240)
    {
        if (!Enabled) return;
        Prepare(control, milliseconds);
        control.Opacity = from;
        DispatcherTimer.RunOnce(() => control.Opacity = 1, TimeSpan.FromMilliseconds(24));
    }
}
