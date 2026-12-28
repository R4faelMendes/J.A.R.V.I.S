using Jarvis.Core;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace Jarvis.Mobile.Views;

public sealed class OrbitaInicio : SKCanvasView
{
    private static readonly Lazy<SKBitmap> Arte = new(() =>
    {
        using var arquivo = typeof(OrbitaInicio).Assembly.GetManifestResourceStream("Jarvis.Mobile.Orbita.png");
        return SKBitmap.Decode(arquivo!);
    });
    private static readonly SKColorFilter Vermelho = SKColorFilter.CreateColorMatrix(new float[]
    {
        0, 0, 1, 0, 0,
        .80f, .16f, 0, 0, 0,
        .78f, .12f, .08f, 0, 0,
        0, 0, 0, 1, 0
    });
    private readonly IDispatcherTimer _timer;
    private readonly System.Diagnostics.Stopwatch _tempo = new();
    private bool _ativo;

    public OrbitaInicio()
    {
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(50);
        _timer.Tick += (_, _) => InvalidateSurface();
        Loaded += (_, _) =>
        {
            App.AtividadeMudou += Visibilidade;
            TemasJarvis.Alterado += Tema;
            Visibilidade(App.EmPrimeiroPlano);
        };
        Unloaded += (_, _) =>
        {
            App.AtividadeMudou -= Visibilidade;
            TemasJarvis.Alterado -= Tema;
            Visibilidade(false);
        };
    }

    private void Tema(object? sender, EventArgs e) => InvalidateSurface();

    public void Ativar(bool ativo)
    {
        _ativo = ativo;
        Visibilidade(App.EmPrimeiroPlano);
    }

    private void Visibilidade(bool primeiroPlano)
    {
        if (primeiroPlano && IsLoaded && _ativo)
        {
            _tempo.Start();
            _timer.Start();
        }
        else
        {
            _timer.Stop();
            _tempo.Stop();
        }
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var c = e.Surface.Canvas;
        c.Clear(SKColors.Transparent);
        using var estado = new SKAutoCanvasRestore(c);
        var t = _tempo.Elapsed.TotalSeconds;
        c.Translate(e.Info.Width * .5f, e.Info.Height * .5f);
        c.Scale(Math.Min(e.Info.Width / 940f, e.Info.Height / 620f) * (1 + .035f * (float)Math.Sin(t * 1.8)));
        using var pincel = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Low,
            ColorFilter = TemasJarvis.Claro ? null : Vermelho };
        c.DrawBitmap(Arte.Value, -600, -420, pincel);
        pincel.ColorFilter = null;
        var cor = SKColor.Parse(TemasJarvis.Atual.Acento);
        for (int i = 0; i < 3; i++)
        {
            using var estadoOrbita = new SKAutoCanvasRestore(c);
            c.RotateDegrees((i - 1) * 22);
            var a = t * (.66 + i * .14) + i * Math.Tau / 3;
            var x = 375 * (float)Math.Cos(a);
            var y = 118 * (float)Math.Sin(a);
            pincel.Style = SKPaintStyle.Stroke;
            pincel.StrokeWidth = 2;
            pincel.Color = cor.WithAlpha(68);
            c.DrawOval(0, 0, 375, 118, pincel);
            pincel.Style = SKPaintStyle.Fill;
            c.DrawCircle(x, y, 15, pincel);
            pincel.Color = cor;
            c.DrawCircle(x, y, 6, pincel);
        }
        using var faixa = new SKPath();
        pincel.Style = SKPaintStyle.Stroke;
        pincel.StrokeWidth = 2.6f;
        pincel.Color = (TemasJarvis.Claro ? new SKColor(72, 201, 255) : new SKColor(255, 101, 73)).WithAlpha(116);
        for (int j = 0; j < 16; j++)
        {
            faixa.Reset();
            faixa.MoveTo(-220, 0);
            for (int i = -212; i <= 220; i += 8)
            {
                var q = i / 220d;
                var y = Math.Sqrt(1 - q * q) * (92 * Math.Sin(4 * q + t * .7 + j * .09) + 42 * Math.Sin(6 * q - t + j * .18));
                faixa.LineTo(i, (float)y);
            }
            c.DrawPath(faixa, pincel);
        }
    }
}
