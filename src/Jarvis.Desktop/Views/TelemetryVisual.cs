using System.Globalization;
using System.Windows;
using System.Windows.Media;
namespace Jarvis.Desktop.Views;
internal static class CorTelemetria
{
    public static Brush Aplicar(Brush brush)
    {
        if (brush is not SolidColorBrush solid) return brush;
        var c = solid.Color;
        var key = c.R < 50 && c.G < 100 && c.B < 120 ? "BordaLinha"
            : c.R > 200 && c.G > 200 && c.B > 200 ? "TextoGelo" : "AcaoCiano";
        return (Brush)Application.Current.Resources[key];
    }
}
public sealed class TelemetryGauge : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(TelemetryGauge), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string Label { get; init; } = "";
    protected override void OnRender(DrawingContext dc)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FormattedText Texto(string text, int size, string color) =>
            new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"),
                size, (Brush)FindResource(color), dpi);
        var label = Texto(Label, 13, "TextoNevoa");
        var percent = Texto(double.IsFinite(Value) ? $"{Value:0}%" : "—", 21, "TextoGelo");
        dc.DrawText(label, new Point(0, 9));
        dc.DrawText(percent, new Point(Math.Max(0, ActualWidth - percent.Width), 1));
        dc.DrawRoundedRectangle((Brush)FindResource("BordaLinha"), null, new Rect(0, 36, ActualWidth, 7), 3.5, 3.5);
        if (double.IsFinite(Value))
            dc.DrawRoundedRectangle((Brush)FindResource("AcaoCiano"), null,
                new Rect(0, 36, ActualWidth * Math.Clamp(Value / 100, 0, 1), 7), 3.5, 3.5);
    }
}
public sealed class TelemetryTrend : FrameworkElement
{
    private readonly Queue<double> _samples = new(); public Brush Accent { get; set; } = Brushes.DeepSkyBlue;
    public void Add(double? value) { if (value is null || !double.IsFinite(value.Value)) return; _samples.Enqueue(value.Value); while (_samples.Count > 24) _samples.Dequeue(); InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        if (_samples.Count < 2) return; var values = _samples.ToArray(); var geometry = new StreamGeometry();
        using (var g = geometry.Open()) { for (var i = 0; i < values.Length; i++) { var p = new Point(i * ActualWidth / Math.Max(1, values.Length - 1), ActualHeight - Math.Clamp(values[i], 0, 100) / 100 * (ActualHeight - 4) - 2); if (i == 0) g.BeginFigure(p, false, false); else g.LineTo(p, true, false); } }
        dc.DrawGeometry(null, new Pen(CorTelemetria.Aplicar(Accent), 1.3), geometry);
    }
}
