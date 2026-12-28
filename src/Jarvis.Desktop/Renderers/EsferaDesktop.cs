using System.Windows;
using SkiaSharp;
using Jarvis.Core;

namespace Jarvis.Desktop.Renderers;

internal static class EsferaDesktop
{
    // As cores do reator não mudam durante a animação. Prepare só os temas usados.
    private static readonly Lazy<SKImage> Azul = new(() => CriarImagem(false));
    private static readonly Lazy<SKImage> Vermelho = new(() => CriarImagem(true));

    private static SKImage CriarImagem(bool ultron)
    {
        var recurso = Application.GetResourceStream(new Uri("pack://application:,,,/Jarvis.Desktop;component/Assets/Artwork/orb.png"));
        using var stream = recurso.Stream;
        using var bitmap = SKBitmap.Decode(stream);
        bitmap.SetImmutable();
        if (!ultron) return SKImage.FromBitmap(bitmap);

        using var filtro = SKColorFilter.CreateColorMatrix(new float[]
        {
            0, 0, 1, 0, 0,
            .80f, .16f, 0, 0, 0,
            .78f, .12f, .08f, 0, 0,
            0, 0, 0, 1, 0
        });
        using var basePaint = new SKPaint { ColorFilter = filtro };
        using var surface = SKSurface.Create(bitmap.Info);
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.DrawBitmap(bitmap, 0, 0, basePaint);
        return surface.Snapshot();
    }

    public static void Desenhar(SKCanvas canvas, int largura, int altura, double tempo, double volume, bool ultron)
    {
        canvas.Clear(SKColors.Transparent);
        using var estado = new SKAutoCanvasRestore(canvas);
        canvas.Translate(largura / 2f, altura / 2f);
        var energia = double.IsFinite(volume) ? (float)Math.Sqrt(Math.Clamp(volume, 0, 1)) : 0;
        canvas.Scale(Math.Min(largura / 1200f, altura / 840f) * (1 + .095f * energia + .035f * (1 - energia) * (float)Math.Sin(tempo * 1.8)));
        canvas.DrawImage((ultron ? Vermelho : Azul).Value, -600, -420, new SKSamplingOptions(SKFilterMode.Linear));
        using var pincel = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.55f, BlendMode = ultron ? SKBlendMode.Plus : SKBlendMode.SrcOver };
        // As órbitas continuam em movimento mesmo nas pausas entre as palavras.
        using var ponto = new SKPaint { IsAntialias = true };
        var luz = ultron ? new SKColor(255, 70, 65) : new SKColor(30, 105, 197);
        for (var i = 0; i < 3; i++)
        {
            using var orbita = new SKAutoCanvasRestore(canvas);
            canvas.RotateDegrees((i - 1) * 22);
            var angulo = tempo * (.66 + i * .14) + i * Math.Tau / 3;
            var x = 375 * (float)Math.Cos(angulo);
            var y = 118 * (float)Math.Sin(angulo);
            pincel.Color = luz.WithAlpha(62);
            canvas.DrawOval(0, 0, 375, 118, pincel);
            ponto.Color = luz.WithAlpha(55);
            canvas.DrawCircle(x, y, 13 + energia * 5, ponto);
            ponto.Color = luz;
            canvas.DrawCircle(x, y, 5 + energia * 3, ponto);
        }
        using var curva = new SKPathBuilder();
        if (energia > .01f) DesenharPulso(canvas, pincel, tempo, energia, ultron);
        pincel.StrokeWidth = 1.55f + energia * .65f;
        var t = tempo * .55 + energia * 1.2;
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
                    var y = Math.Sqrt(1-q*q) * ((48+32*k+46*energia)*Math.Sin(4*q+t+k*1.8+f*1.1)
                        +(37+energia*22)*Math.Sin(6*q-t+f*2+k)+energia*16*Math.Sin(14*q+tempo*9+f)+85*(f-.5)) + q*(k-1)*45;
                    if (i == -220) curva.MoveTo(i, (float)y);
                    else curva.LineTo(i, (float)y);
                }
                using var faixa = curva.Detach();
                canvas.DrawPath(faixa, pincel);
            }
        }
    }
    private static void DesenharPulso(SKCanvas canvas, SKPaint pincel, double tempo, float energia, bool ultron)
    {
        var cor = ultron ? new SKColor(255, 59, 53) : new SKColor(26, 145, 255);
        using var borda = new SKPathBuilder();
        using var barras = new SKPathBuilder();
        for (var i = 0; i < 288; i++)
        {
            var angulo = i * Math.Tau / 288;
            var raio = (float)(218 * FormaEsferaAudio.Raio(angulo, tempo, energia));
            var x = (float)Math.Cos(angulo);
            var y = (float)Math.Sin(angulo);
            if (i == 0) borda.MoveTo(raio, 0);
            else borda.LineTo(raio * x, raio * y);
            var pico = energia * (9 + 22 * MathF.Abs(MathF.Sin(i * .63f + (float)tempo * 7)));
            barras.MoveTo((raio + 6) * x, (raio + 6) * y);
            barras.LineTo((raio + 6 + pico) * x, (raio + 6 + pico) * y);
        }
        borda.Close();
        using var onda = borda.Detach();
        using var espectro = barras.Detach();
        pincel.StrokeWidth = 14;
        pincel.Color = cor.WithAlpha((byte)(energia * 52));
        canvas.DrawPath(onda, pincel);
        pincel.StrokeWidth = 2;
        pincel.Color = cor.WithAlpha((byte)(energia * 210));
        canvas.DrawPath(espectro, pincel);
        pincel.Color = (ultron ? new SKColor(255, 161, 130) : new SKColor(114, 207, 255)).WithAlpha((byte)(energia * 240));
        canvas.DrawPath(onda, pincel);
    }
}
