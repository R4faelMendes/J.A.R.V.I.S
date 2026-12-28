using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;
public sealed partial class NucleoPage : PaginaBase
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _busy; private TextBlock _song = null!, _artist = null!, _device = null!, _connection = null!, _tempo = null!; private TelemetryGauge _cpuGauge = null!, _ramGauge = null!; private TelemetryTrend _cpuTrend = null!, _ramTrend = null!; private Image _cover = null!; private ProgressBar _posicao = null!; private TextBlock _iconePlay = null!;
    private Window? _janela;
    private byte[]? _ultimaCapa;
    private int _larguraCapa;
    private bool _detalhesAbertos;
    private bool Ativo => _detalhesAbertos && IsLoaded && IsVisible && _janela?.WindowState != WindowState.Minimized;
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
    private static TextBlock T(string text, double size = 12, string cor = Theme.Nevoa)
    {
        var label = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, FontFamily = (FontFamily)Application.Current.Resources["FonteTexto"] };
        label.SetResourceReference(TextBlock.ForegroundProperty, cor == Theme.CianoHolo ? "AcaoCiano" : cor == Theme.Gelo ? "TextoGelo" : "TextoNevoa");
        return label;
    }
    private static Border Card(UIElement content) {
        var card = new Border { Child = content, Padding = new Thickness(16), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16) };
        card.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo"); card.SetResourceReference(Border.BorderBrushProperty, "BordaLinha"); return card;
    }
    private Button Go(string titulo, PageType pagina, bool abrirSegundaAba = false)
    {
        var linha = new DockPanel();
        var seta = new System.Windows.Shapes.Path { Data = Geometry.Parse("M1,1 L6,6 L1,11"), StrokeThickness = 1.6,
            Width = 9, Height = 13, Margin = new Thickness(12,0,0,0), VerticalAlignment = VerticalAlignment.Center };
        seta.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "TextoNevoa");
        DockPanel.SetDock(seta, Dock.Right);
        linha.Children.Add(seta);
        linha.Children.Add(T(titulo, 14, Theme.Gelo));
        var botao = new Button { Content = linha, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(14, 11, 14, 11) };
        System.Windows.Automation.AutomationProperties.SetName(botao, titulo);
        botao.Click += (_, _) =>
        {
            var janela = Window.GetWindow(this) as MainWindow;
            Navegar(pagina);
            if (abrirSegundaAba) janela?.MostrarDetalhes(pagina);
        };
        return botao;
    }
    protected override void Montar(Grid container)
    {
        var root = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        var left = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
        var quick = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };  quick.Children.Add(Go("Aplicativos", PageType.Apps)); quick.Children.Add(Go("Organizar janelas", PageType.Apps, true));
        quick.Children.Add(Go("Modo de jogo", PageType.ModoJogo)); root.Children.Add(left);
        var side = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
        Grid.SetColumn(side, 1);
        var sys = new StackPanel(); sys.Children.Add(T("Computador", 13, Theme.Gelo));
        Grid Metric(string label, TelemetryGauge gauge, TelemetryTrend trend) { var row = new Grid { Margin = new Thickness(0, 18, 0, 0) }; row.ColumnDefinitions.Add(new() { Width = new GridLength(42) }); row.ColumnDefinitions.Add(new() { Width = new GridLength(100) }); row.ColumnDefinitions.Add(new()); var text = T(label, 11, Theme.Gelo); text.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(text); gauge.Width = 96; gauge.Height = 42; Grid.SetColumn(gauge, 1); row.Children.Add(gauge); trend.Height = 32; trend.Margin = new Thickness(12, 0, 0, 0); Grid.SetColumn(trend, 2); row.Children.Add(trend); return row; }
        _cpuGauge = new TelemetryGauge(); _ramGauge = new TelemetryGauge { Accent = B(Theme.Gelo) }; _cpuTrend = new TelemetryTrend(); _ramTrend = new TelemetryTrend { Accent = B(Theme.Gelo) }; sys.Children.Add(Metric("CPU", _cpuGauge, _cpuTrend)); sys.Children.Add(Metric("RAM", _ramGauge, _ramTrend)); var detail = Go("Ver desempenho", PageType.Desempenho); detail.Margin = new Thickness(0, 12, 0, 0); sys.Children.Add(detail); left.Children.Add(Card(sys)); left.Children.Add(quick);
        var phone = new StackPanel(); phone.Children.Add(T("Celular", 13, Theme.Gelo)); _device = T("Nenhum celular conectado", 13, Theme.Gelo); _device.Margin = new Thickness(0, 16, 0, 4); phone.Children.Add(_device); _connection = T("Leia o código QR no celular.", 10); phone.Children.Add(_connection); phone.Children.Add(Go("Parear celular", PageType.Celular, true)); var phoneCard = Card(phone); phoneCard.Margin = new Thickness(0, 12, 0, 0); side.Children.Add(phoneCard); root.Children.Add(side);
        var music = new StackPanel(); music.Children.Add(T("Música", 13, Theme.Gelo)); var track = new Grid { Margin = new Thickness(0, 16, 0, 12) }; track.ColumnDefinitions.Add(new() { Width = new GridLength(64) }); track.ColumnDefinitions.Add(new()); _cover = new Image { Stretch = Stretch.UniformToFill }; var album = new Grid(); album.Children.Add(new Border { Background = (Brush)Application.Current.Resources["BordaLinha"], CornerRadius = new CornerRadius(8) }); album.Children.Add(new TextBlock { Text = "♫", FontSize = 26, Foreground = (Brush)Application.Current.Resources["AcaoCiano"], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }); album.Children.Add(_cover); album.Width = 54; album.Height = 54; track.Children.Add(album); var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; _song = T("Spotify", 15, Theme.Gelo); _artist = T("Conecte seu player para ouvir.", 11); names.Children.Add(_song); names.Children.Add(_artist); Grid.SetColumn(names, 1); track.Children.Add(names); music.Children.Add(track); _posicao = new ProgressBar { Height = 3, Maximum = 100, Margin = new Thickness(0, 0, 0, 5) }; _tempo = T("", 10); music.Children.Add(_posicao); music.Children.Add(_tempo); var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (label, cmd) in new[] { ("|‹", ComandoMidia.Anterior), ("▶", ComandoMidia.Alternar), ("›|", ComandoMidia.Proxima) }) { var icone = T(label,16,Theme.CianoHolo); var b = new Button { Content = icone, FontSize = 16, Width = 48, Height = 40, Padding = new Thickness(0), Margin = new Thickness(0, 0, 12, 0), Foreground = B(Theme.CianoHolo), Background = Brushes.Transparent }; b.Click += async (_, _) => await MidiaAsync(cmd); controls.Children.Add(b); if (cmd == ComandoMidia.Alternar) _iconePlay = icone; }
        music.Children.Add(controls); var mc = Card(music); mc.Margin = new Thickness(0, 16, 0, 0); side.Children.Add(mc);
        MontarInicio(container, root);
    }
    private async Task MidiaAsync(ComandoMidia cmd) { try { if (!await ServicosAplicacao.Midia.ExecutarAsync(cmd)) MostrarToast("Abra o Spotify e inicie uma música no PC."); await AtualizarAsync(); } catch (Exception ex) { MostrarToast(ex.Message); } }
    private async Task AtualizarAsync()
    {
        if (_busy || !Ativo) return; _busy = true; try
        {
            var t = await ServicosAplicacao.Telemetria.ObterAsync(); if (!Ativo) return; _cpuGauge.Value = t.Cpu ?? double.NaN; _ramGauge.Value = t.Memoria ?? double.NaN; _cpuTrend.Add(t.Cpu); _ramTrend.Add(t.Memoria);
            var device = ServicosAplicacao.EstadoCelular; _device.Text = device?.Nome ?? "Nenhum celular conectado"; _connection.Text = device is null ? "Conecte o app pelo QR code" : device.Conexao + (device.Bateria.HasValue ? $" · {device.Bateria}% de bateria" : " · app autenticado");
            var m = await ServicosAplicacao.Midia.ObterEstadoAsync(); if (!Ativo) return; _song.Text = m.Disponivel ? m.Titulo : "Spotify"; _artist.Text = m.Disponivel ? m.Artista : "Abra o player e inicie uma música."; _iconePlay.Text = m.Tocando ? "Ⅱ" : "▶";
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

