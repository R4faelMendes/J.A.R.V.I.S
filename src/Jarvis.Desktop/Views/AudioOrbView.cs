using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Jarvis.Core;
using Jarvis.Desktop.Services;
using Jarvis.Desktop.Renderers;
using SkiaSharp.Views.WPF;
namespace Jarvis.Desktop.Views;

/// <summary>Visualizador circular da voz do Jarvis, com movimento em repouso e com fallback WPF.</summary>
public sealed class AudioOrbView : Grid
{
    public static readonly DependencyProperty EstadoProperty = DependencyProperty.Register(nameof(Estado), typeof(ReactorState), typeof(AudioOrbView), new PropertyMetadata(ReactorState.Repouso, MudouPropriedade));
    public static readonly DependencyProperty NivelAudioProperty = DependencyProperty.Register(nameof(NivelAudio), typeof(double), typeof(AudioOrbView), new PropertyMetadata(0d, MudouNivelAudio));
    public ReactorState Estado { get => (ReactorState)GetValue(EstadoProperty); set => SetValue(EstadoProperty, value); }
    public double NivelAudio { get => (double)GetValue(NivelAudioProperty); set => SetValue(NivelAudioProperty, value); }
    private readonly SKElement _canvas = new();
    private readonly Fallback _fallback = new() { Visibility = Visibility.Collapsed };
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render);
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private Window? _window;
    private double _nivel, _ultimo, _fase;
    private bool _skia = true;
    private bool Animar => !ConfiguracaoApp.ModoEconomico && Estado != ReactorState.Economico;
    private bool VozAtiva => Estado is ReactorState.Falando or ReactorState.Ouvindo;
    private bool Visivel => IsLoaded && IsVisible && _window?.WindowState != WindowState.Minimized;
    private double NivelAlvo => VozAtiva && double.IsFinite(NivelAudio) ? Math.Max(0, NivelAudio) : 0;
    private ReactorState EstadoVisual => _nivel > .004 && !VozAtiva ? ReactorState.Falando : Estado;
    private static void MudouPropriedade(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((AudioOrbView)d).Sincronizar();
    private static void MudouNivelAudio(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var orb = (AudioOrbView)d;
        if (orb.VozAtiva && !orb._timer.IsEnabled && !ConfiguracaoApp.ReduzirAnimacoes)
            orb.Sincronizar();
    }
    public AudioOrbView()
    {
        IsHitTestVisible = false; ClipToBounds = true; Children.Add(_canvas); Children.Add(_fallback);
        _canvas.PaintSurface += (_, e) => {
            try { EsferaDesktop.Desenhar(e.Surface.Canvas, e.Info.Width, e.Info.Height, _fase, _nivel, TemaVisual.Atual == "ultron"); }
            catch { _skia = false; _canvas.Visibility = Visibility.Collapsed; _fallback.Visibility = Visibility.Visible; AtualizarDesenho(); }
        };
        _timer.Tick += (_, _) => {
            var agora = _clock.Elapsed.TotalSeconds;
            var alvo = NivelAlvo;
            var nivelAnterior = _nivel;
            var intervalo = Math.Clamp(agora - _ultimo, 0, .15);
            _ultimo = agora;
            _nivel = FormaEsferaAudio.Suavizar(_nivel, alvo, intervalo);
            _fase += intervalo * (Estado == ReactorState.Pensando ? 1.6 : .96 + 3.2 * _nivel);
            if (alvo == 0 && _nivel < .004) { _nivel = 0; if (!Animar) _timer.Stop(); }
            if (Animar || _nivel > 0 || nivelAnterior > 0) AtualizarDesenho();
        };
        Loaded += (_, _) => { _window = Window.GetWindow(this); if (_window is not null) _window.StateChanged += Mudou; ConfiguracaoApp.ConfiguracoesAlteradas += Mudou; ServicosAplicacao.Jogo.Alterado += Mudou; TemaVisual.Alterado += Mudou; Sincronizar(); };
        Unloaded += (_, _) => { _timer.Stop(); if (_window is not null) _window.StateChanged -= Mudou; ConfiguracaoApp.ConfiguracoesAlteradas -= Mudou; ServicosAplicacao.Jogo.Alterado -= Mudou; TemaVisual.Alterado -= Mudou; _window = null; };
        IsVisibleChanged += (_, _) => Sincronizar();
    }
    private void Mudou(object? s, EventArgs e) => Dispatcher.InvokeAsync(Sincronizar);
    private void Sincronizar()
    {
        var animar = Animar || NivelAlvo > 0 || _nivel > .004;
        var intervalo = TimeSpan.FromMilliseconds(ServicosAplicacao.Jogo.Ativo ? 250 : ConfiguracaoApp.ModoEconomico ? 125 : VozAtiva || Estado == ReactorState.Pensando ? 1000d / 30 : 50);
        if (_timer.Interval != intervalo) _timer.Interval = intervalo;
        if (Visivel && animar && !ConfiguracaoApp.ReduzirAnimacoes) {
            if (!_timer.IsEnabled) { _ultimo = _clock.Elapsed.TotalSeconds; _timer.Start(); }
        } else { _timer.Stop(); if (!animar || ConfiguracaoApp.ReduzirAnimacoes) _nivel = 0; }
        // Um nível recebido durante a fala é interpolado pelo timer; não redesenhe a cada binding.
        if (Visivel && !_timer.IsEnabled) AtualizarDesenho();
    }
    private void AtualizarDesenho()
    {
        if (_skia) _canvas.InvalidateVisual();
        else { _fallback.Nivel = _nivel; _fallback.Tempo = _fase; _fallback.Estado = EstadoVisual; _fallback.InvalidateVisual(); }
    }
    private sealed class Fallback : FrameworkElement
    {
        public double Nivel, Tempo;
        public ReactorState Estado;
        protected override void OnRender(DrawingContext dc)
        {
            var center = new Point(ActualWidth / 2, ActualHeight / 2); var radius = Math.Min(ActualWidth, ActualHeight) * .285;
            var accent = (Color)ColorConverter.ConvertFromString(TemaVisual.Acento);
            var fundo = (Color)ColorConverter.ConvertFromString(TemaVisual.Fundo);
            var energia = Estado is ReactorState.Falando or ReactorState.Ouvindo ? Nivel : 0;
            radius *= 1 + .035 * Math.Sin(Tempo * 1.8);
            var halo = new RadialGradientBrush(Color.FromArgb(38, accent.R, accent.G, accent.B), Colors.Transparent);
            dc.DrawEllipse(halo, null, center, radius * 1.7, radius * 1.7);
            var sphere = new RadialGradientBrush(Color.FromArgb(95, accent.R, accent.G, accent.B), fundo) { GradientOrigin = new Point(.3, .25) };
            dc.DrawEllipse(sphere, null, center, radius, radius);
            var geometry = new StreamGeometry(); using (var path = geometry.Open()) {
                for (var i = 0; i < 192; i++) { var a = i * Math.PI * 2 / 192; var r = radius * FormaEsferaAudio.Raio(a, Tempo, energia); var point = new Point(center.X + Math.Cos(a) * r, center.Y + Math.Sin(a) * r); if (i == 0) path.BeginFigure(point, false, true); else path.LineTo(point, true, false); }
            }
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)), 8), geometry);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(accent), 2), geometry);
        }
    }
}
