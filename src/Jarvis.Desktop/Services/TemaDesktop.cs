using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Jarvis.Desktop.Services;

public static class TemaDesktop
{
    private static bool _iniciado;
    private static readonly ConditionalWeakTable<FrameworkElement, Dictionary<DependencyProperty, Brush>> Originais = new();
    public static void Iniciar()
    {
        if (_iniciado) return;
        _iniciado = true;
        var path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jarvis", "tema-desktop.txt");
        try { if (System.IO.File.Exists(path)) TemaVisual.Escolher(System.IO.File.ReadAllText(path).Trim()); } catch (IOException) { }
        TemaVisual.AplicarRecursos();
        TemaVisual.Alterado += (_, _) => {
            try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!); System.IO.File.WriteAllText(path, TemaVisual.Atual); } catch (IOException) { }
            if (Application.Current is { } app) foreach (Window w in app.Windows) Aplicar(w);
        };
        EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) => { if (sender is FrameworkElement e) AplicarElemento(e); }));
    }
    public static void Aplicar(DependencyObject root)
    {
        if (root is FrameworkElement e) AplicarElemento(e);
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) Aplicar(VisualTreeHelper.GetChild(root, i));
    }
    private static void AplicarElemento(FrameworkElement e)
    {
        DependencyProperty[] props = e switch {
            Border => [Border.BackgroundProperty, Border.BorderBrushProperty],
            TextBlock => [TextBlock.ForegroundProperty],
            Control => [Control.BackgroundProperty, Control.ForegroundProperty, Control.BorderBrushProperty],
            Panel => [Panel.BackgroundProperty],
            Shape => [Shape.FillProperty, Shape.StrokeProperty],
            _ => []
        };
        var originals = Originais.GetOrCreateValue(e);
        foreach (var prop in props)
        {
            if (e.GetValue(prop) is not Brush brush || brush is not SolidColorBrush solid) continue;
            // Dynamic resources retain their own bindings.
            var source = DependencyPropertyHelper.GetValueSource(e, prop);
            if (source.IsExpression || source.BaseValueSource != BaseValueSource.Local) continue;
            if (!originals.TryGetValue(prop, out var original)) originals[prop] = original = brush;
            if (original is not SolidColorBrush b) continue;
            var c = b.Color;
            if (c.A == 0) continue;
            int max = Math.Max(c.R, Math.Max(c.G, c.B)), min = Math.Min(c.R, Math.Min(c.G, c.B));
            bool foreground = prop == TextBlock.ForegroundProperty || prop == Control.ForegroundProperty;
            bool border = prop == Border.BorderBrushProperty || prop == Control.BorderBrushProperty;
            bool accent = c.G > 120 && c.G > c.R * 1.4 && c.G > c.B * 1.3;
            string? key = accent ? "AcaoCiano" : foreground && max - min < 65 ? (max > 200 ? "TextoGelo" : "TextoNevoa")
                : border && max < 150 ? "BordaLinha" : !foreground && !border && max < 90 ? "PainelVidroEscuroFundo" : null;
            if (key is not null && Application.Current?.Resources[key] is Brush mapped) e.SetCurrentValue(prop, mapped);
        }
    }
}
