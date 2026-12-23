using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;
public sealed class NucleoPage : PaginaBase
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _busy; private TextBlock _song = null!, _artist = null!, _device = null!, _connection = null!, _tempo = null!; private TelemetryGauge _cpuGauge = null!, _ramGauge = null!; private TelemetryTrend _cpuTrend = null!, _ramTrend = null!; private Image _cover = null!; private ProgressBar _posicao = null!; private StackPanel _emailRows = new(); private TextBlock _iconePlay = null!; private DateTime _emailSync = DateTime.MinValue;
    private Window? _janela;
    private byte[]? _ultimaCapa;
    private int _larguraCapa;
    private bool Ativo => IsLoaded && IsVisible && _janela?.WindowState != WindowState.Minimized;
    public Action? AtivarEscutaCallback { get; set; }
    public NucleoPage() : base("", "", false)
    {
        _timer.Tick += async (_, _) => await AtualizarAsync();
        IsVisibleChanged += (_, _) => AtualizarVisibilidade();
        Loaded += (_, _) =>
        {
            _janela = Window.GetWindow(this);
            if (_janela is not null) _janela.StateChanged += AoMudarJanela;
            AtualizarVisibilidade();
        };
        Unloaded += (_, _) =>
        {
            _timer.Stop();
            if (_janela is not null) _janela.StateChanged -= AoMudarJanela;
            _janela = null;
        };
    }

    private void AoMudarJanela(object? sender, EventArgs e) => AtualizarVisibilidade();

    private void AtualizarVisibilidade()
    {
        if (!Ativo) { _timer.Stop(); return; }
        if (_timer.IsEnabled) return;
        _timer.Start();
        _ = AtualizarAsync();
    }
    private static Brush B(string cor) => (Brush)new BrushConverter().ConvertFromString(cor)!;
    private static TextBlock T(string text, double size = 12, string cor = Theme.Nevoa) => new() { Text = text, FontSize = size, Foreground = B(cor), TextWrapping = TextWrapping.Wrap, FontFamily = (FontFamily)Application.Current.Resources["FonteTexto"] };
    private static Border Card(UIElement content) {
        var card = new Border { Child = content, Padding = new Thickness(16), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5) };
        card.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo"); card.SetResourceReference(Border.BorderBrushProperty, "BordaLinha"); return card;
    }
    private Button Go(string title, PageType page) { var b = new Button { Content = title, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(12, 12, 10, 12), Background = B("#181818") }; b.Click += (_, _) => Navegar(page); return b; }
    protected override void Montar(Grid container)
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new() { Width = new GridLength(1.3, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        var center = new Grid { Margin = new Thickness(0, 0, 18, 0) };
        center.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        center.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var reactor = new AudioOrbView { MaxHeight = 420, MinHeight = 120 };
        reactor.SetBinding(AudioOrbView.EstadoProperty, new Binding("EstadoReator"));
        reactor.SetBinding(AudioOrbView.NivelAudioProperty, new Binding("NivelAudio"));
        center.Children.Add(reactor);
        var shortcuts = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (label, page) in new[] { ("Aplicativos", PageType.Apps), ("Agenda", PageType.Agenda), ("Desempenho", PageType.Desempenho), ("Dispositivos", PageType.Celular) })
        {
            var button = new Button { Content = label, Margin = new Thickness(4), Padding = new Thickness(12, 8, 12, 8) };
            button.Click += (_, _) => Navegar(page); shortcuts.Children.Add(button);
        }
        Grid.SetRow(shortcuts, 1); center.Children.Add(shortcuts); root.Children.Add(center);
        var side = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        var sys = new StackPanel();
        _cpuGauge = new TelemetryGauge(); _ramGauge = new TelemetryGauge();
        _cpuTrend = new TelemetryTrend(); _ramTrend = new TelemetryTrend();
        foreach (var (label, gauge, trend) in new[] { ("CPU", _cpuGauge, _cpuTrend), ("RAM", _ramGauge, _ramTrend) })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
            row.Children.Add(T(label, 13, Theme.Gelo)); gauge.Width = 100; gauge.Height = 36;
            row.Children.Add(gauge); trend.Width = 90; trend.Height = 30; row.Children.Add(trend); sys.Children.Add(row);
        }
        sys.Children.Add(Go("Desempenho", PageType.Desempenho)); side.Children.Add(Card(sys));
        var phone = new StackPanel(); _device = T("Nenhum celular conectado", 14, Theme.Gelo); _connection = T("", 12);
        phone.Children.Add(_device); phone.Children.Add(_connection); phone.Children.Add(Go("Dispositivos", PageType.Celular));
        var pc = Card(phone); pc.Margin = new Thickness(0, 12, 0, 0); side.Children.Add(pc);
        var music = new StackPanel(); _song = T("Spotify", 15, Theme.Gelo); _artist = T("", 12);
        _cover = new Image { Width = 48, Height = 48 }; music.Children.Add(_cover); music.Children.Add(_song); music.Children.Add(_artist);
        _posicao = new ProgressBar { Height = 3, Maximum = 100 }; _tempo = T("", 10);
        music.Children.Add(_posicao); music.Children.Add(_tempo);
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        _iconePlay = T("▶", 16, Theme.CianoHolo);
        foreach (var (label, cmd) in new[] { ("|‹", ComandoMidia.Anterior), ("▶", ComandoMidia.Alternar), ("›|", ComandoMidia.Proxima) })
        {
            var button = new Button { Content = label, Width = 45, Margin = new Thickness(0, 5, 6, 0) };
            button.Click += async (_, _) => await MidiaAsync(cmd); controls.Children.Add(button);
            if (cmd == ComandoMidia.Alternar) { _iconePlay = T("▶", 16, Theme.CianoHolo); button.Content = _iconePlay; }
        }
        music.Children.Add(controls); var mc = Card(music); mc.Margin = new Thickness(0, 12, 0, 0); side.Children.Add(mc);
        Grid.SetColumn(side, 1); root.Children.Add(side); container.Children.Add(root);
    }
    private async Task MidiaAsync(ComandoMidia cmd) { try { if (!await ServicosAplicacao.Midia.ExecutarAsync(cmd)) MostrarToast("Abra o Spotify e inicie uma música no PC."); await AtualizarAsync(); } catch (Exception ex) { MostrarToast(ex.Message); } }
    private async Task AtualizarAsync()
    {
        if (_busy || !Ativo) return; _busy = true; try
        {
            var t = await ServicosAplicacao.Telemetria.ObterAsync(); if (!Ativo) return; _cpuGauge.Value = t.Cpu ?? double.NaN; _ramGauge.Value = t.Memoria ?? double.NaN; _cpuTrend.Add(t.Cpu); _ramTrend.Add(t.Memoria);
            var device = ServicosAplicacao.EstadoCelular; _device.Text = device?.Nome ?? "Nenhum celular conectado"; _connection.Text = device is null ? "Offline" : device.Conexao + (device.Bateria.HasValue ? $" · {device.Bateria}% de bateria" : " · app autenticado");
            var m = await ServicosAplicacao.Midia.ObterEstadoAsync(); if (!Ativo) return; _song.Text = m.Disponivel ? m.Titulo : "Spotify"; _artist.Text = m.Disponivel ? m.Artista : "Sem reprodução"; _iconePlay.Text = m.Tocando ? "Ⅱ" : "▶";
            await AtualizarCapaAsync(m.Capa);
            if (!Ativo) return;
            _posicao.Value = m.DuracaoSegundos > 0 ? Math.Clamp(m.PosicaoSegundos / m.DuracaoSegundos * 100, 0, 100) : 0; _tempo.Text = m.DuracaoSegundos > 0 ? $"{TimeSpan.FromSeconds(m.PosicaoSegundos):m\\:ss}   /   {TimeSpan.FromSeconds(m.DuracaoSegundos):m\\:ss}" : "";

        }
        catch { }
        finally { _busy = false; }
    }

    private async Task AtualizarCapaAsync(byte[]? capa)
    {
        if (capa is not { Length: > 0 })
        {
            _ultimaCapa = null;
            _cover.Source = null;
            return;
        }

        var largura = (int)Math.Ceiling(54 * VisualTreeHelper.GetDpi(_cover).DpiScaleX);
        if (largura == _larguraCapa && capa.AsSpan().SequenceEqual(_ultimaCapa)) return;
        var imagem = await Task.Run(() =>
        {
            try
            {
                using var stream = new System.IO.MemoryStream(capa, false);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.DecodePixelWidth = largura;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch { return null; }
        });
        if (!Ativo) return;
        _ultimaCapa = capa;
        _larguraCapa = largura;
        _cover.Source = imagem;
    }
}

