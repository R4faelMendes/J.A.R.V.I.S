using System.Windows;
using SkiaSharp;

namespace Jarvis.Desktop.Renderers;

internal static class EsferaDesktop
{
    private static readonly Lazy<SKBitmap> Base = new(() =>
    {
        var recurso = Application.GetResourceStream(new Uri("pack://application:,,,/Jarvis.Desktop;component/Assets/Artwork/orb.png"));
        using var stream = recurso.Stream;
        return SKBitmap.Decode(stream);
    });

    public static void Desenhar(SKCanvas canvas, int largura, int altura, double tempo, double volume, bool ultron)
    {
        canvas.Clear(SKColors.Transparent);
        using var estado = new SKAutoCanvasRestore(canvas);
        canvas.Translate(largura / 2f, altura / 2f);
        canvas.Scale(Math.Min(largura / 1200f, altura / 840f) * (1 + .06f * (float)Math.Clamp(volume, 0, 1)));
        using var filtro = ultron ? SKColorFilter.CreateColorMatrix(new float[]
        {
            0, 0, 1, 0, 0,
            .80f, .16f, 0, 0, 0,
            .78f, .12f, .08f, 0, 0,
            0, 0, 0, 1, 0
        }) : null;
        using var basePaint = new SKPaint { ColorFilter = filtro };
        canvas.DrawBitmap(Base.Value, -600, -420, new SKSamplingOptions(SKFilterMode.Linear), basePaint);
        using var pincel = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.55f, BlendMode = SKBlendMode.Plus };
        using var curva = new SKPathBuilder();
        var t = tempo * .55;
        for (int k = 0; k < 3; k++)
        {
            pincel.Color = ultron
                ? k switch { 0 => new SKColor(245,20,31,54), 1 => new SKColor(255,101,73,80), _ => new SKColor(255,30,48,60) }
                : k switch { 0 => new SKColor(10,147,255,54), 1 => new SKColor(0,218,255,80), _ => new SKColor(23,107,255,60) };
            for (int j = 0; j < 40; j++)
            {
                var f = j / 40d;
                for (int i = -220; i <= 220; i += 5)
                {
                    var q = i / 220d;
                    var y = Math.Sqrt(1-q*q) * ((48+32*k+20*volume)*Math.Sin(4*q+t+k*1.8+f*1.1)
                        +37*Math.Sin(6*q-t+f*2+k)+85*(f-.5)) + q*(k-1)*45;
                    if (i == -220) curva.MoveTo(i, (float)y);
                    else curva.LineTo(i, (float)y);
                }
                using var faixa = curva.Detach();
                canvas.DrawPath(faixa, pincel);
            }
        }
    }
}
