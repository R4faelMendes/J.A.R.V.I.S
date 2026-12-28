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
    private bool _busy; private TextBlock _song = null!, _artist = null!, _device = null!, _connection = null!, _tempo = null!; private TelemetryGauge _cpuGauge = null!, _ramGauge = null!; private TelemetryTrend _cpuTrend = null!, _ramTrend = null!; private Image _cover = null!; private ProgressBar _posicao = null!; private Button _reproducao = null!;
    private Window? _janela;
    private byte[]? _ultimaCapa;
    private int _larguraCapa;
    private bool Ativo => IsLoaded && IsVisible && _janela?.WindowState != WindowState.Minimized;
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
        var card = new Border { Child = content, Padding = new Thickness(14, 10, 14, 10), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16) };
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
        linha.Children.Add(T(titulo, 13, Theme.Gelo));
        var botao = new Button { Content = linha, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(12, 7, 12, 7) };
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
        var root = new StackPanel { MaxWidth = 690, Margin = new Thickness(12, 4, 14, 4), VerticalAlignment = VerticalAlignment.Center };
        var quick = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-4, 2, -4, 0) };
        quick.Children.Add(Go("Aplicativos", PageType.Apps));
        quick.Children.Add(Go("Organizar janelas", PageType.Apps, true));
        quick.Children.Add(Go("Modo de jogo", PageType.ModoJogo));
        foreach (Button button in quick.Children)
        {
            button.Content = System.Windows.Automation.AutomationProperties.GetName(button);
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.FontSize = 13;
            button.Margin = new Thickness(4, 4, 4, 0);
            button.Padding = new Thickness(8, 6, 8, 6);
        }
        var sys = new StackPanel(); sys.Children.Add(T("Computador", 13, Theme.Gelo));
        Grid Metric(string label, TelemetryGauge gauge, TelemetryTrend trend) { var row = new Grid { Margin = new Thickness(0, 5, 0, 0) }; row.ColumnDefinitions.Add(new() { Width = new GridLength(42) }); row.ColumnDefinitions.Add(new() { Width = new GridLength(100) }); row.ColumnDefinitions.Add(new()); var text = T(label, 11, Theme.Gelo); text.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(text); gauge.Width = 96; gauge.Height = 42; Grid.SetColumn(gauge, 1); row.Children.Add(gauge); trend.Height = 32; trend.Margin = new Thickness(12, 0, 0, 0); Grid.SetColumn(trend, 2); row.Children.Add(trend); return row; }
        _cpuGauge = new TelemetryGauge(); _ramGauge = new TelemetryGauge { Accent = B(Theme.Gelo) }; _cpuTrend = new TelemetryTrend(); _ramTrend = new TelemetryTrend { Accent = B(Theme.Gelo) }; sys.Children.Add(Metric("CPU", _cpuGauge, _cpuTrend)); sys.Children.Add(Metric("RAM", _ramGauge, _ramTrend)); var detail = Go("Ver desempenho", PageType.Desempenho); detail.Margin = new Thickness(0, 8, 0, 0); sys.Children.Add(detail); root.Children.Add(Card(sys)); root.Children.Add(quick);
        var phone = new StackPanel(); phone.Children.Add(T("Celular", 13, Theme.Gelo)); _device = T("Nenhum celular conectado", 13, Theme.Gelo); _device.Margin = new Thickness(0, 6, 0, 2); phone.Children.Add(_device); _connection = T("Leia o código QR no celular.", 10); phone.Children.Add(_connection); phone.Children.Add(Go("Parear celular", PageType.Celular, true)); var phoneCard = Card(phone); phoneCard.Margin = new Thickness(0, 8, 0, 0); root.Children.Add(phoneCard);
        var music = new StackPanel(); music.Children.Add(T("Música", 13, Theme.Gelo)); var track = new Grid { Margin = new Thickness(0, 6, 0, 6) }; track.ColumnDefinitions.Add(new() { Width = new GridLength(64) }); track.ColumnDefinitions.Add(new()); _cover = new Image { Stretch = Stretch.UniformToFill }; var album = new Grid(); var fundoAlbum = new Border { CornerRadius = new CornerRadius(8) };
        fundoAlbum.SetResourceReference(Border.BackgroundProperty, "BordaLinha");
        var nota = new TextBlock { Text = "♫", FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        nota.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano");
        album.Children.Add(fundoAlbum);
        album.Children.Add(nota);
        album.Children.Add(_cover); album.Width = 54; album.Height = 54; track.Children.Add(album); var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; _song = T("Spotify", 15, Theme.Gelo); _artist = T("Inicie a reprodução no computador.", 11); names.Children.Add(_song); names.Children.Add(_artist); Grid.SetColumn(names, 1); track.Children.Add(names); music.Children.Add(track); _posicao = new ProgressBar { Height = 3, Maximum = 100, Margin = new Thickness(0, 0, 0, 5) }; _tempo = T("", 10); music.Children.Add(_posicao); music.Children.Add(_tempo); var controls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        foreach (var (nome, comando, desenho) in new[]
        {
            ("Faixa anterior", ComandoMidia.Anterior, "M3 2 H5 V18 H3 Z M17 2 L6 10 L17 18 Z"),
            ("Reproduzir", ComandoMidia.Alternar, "M4 2 L18 10 L4 18 Z"),
            ("Próxima faixa", ComandoMidia.Proxima, "M15 2 H17 V18 H15 Z M3 2 L14 10 L3 18 Z")
        })
        {
            var botao = new Button { Width = 48, Height = 42, Padding = new Thickness(0), Margin = new Thickness(0,0,10,0) };
            if (comando == ComandoMidia.Alternar)
            {
                _reproducao = botao;
                botao.Style = (Style)FindResource("BotaoPrimario");
            }
            DefinirIcone(botao, nome, desenho);
            botao.Click += async (_, _) =>
            {
                botao.IsEnabled = false;
                try { await MidiaAsync(comando); }
                finally { botao.IsEnabled = true; }
            };
            controls.Children.Add(botao);
        }
        music.Children.Add(controls); var mc = Card(music); mc.Margin = new Thickness(0, 10, 0, 0); root.Children.Add(mc);
        MontarInicio(container, root);
    }
    private static void DefinirIcone(Button botao, string nome, string desenho)
    {
        if (Equals(botao.ToolTip, nome)) return;
        var icone = new System.Windows.Shapes.Path { Data = Geometry.Parse(desenho), Width = 20, Height = 20 };
        icone.SetBinding(System.Windows.Shapes.Shape.FillProperty, new Binding("Foreground") { Source = botao });
        botao.Content = icone;
        botao.ToolTip = nome;
        System.Windows.Automation.AutomationProperties.SetName(botao, nome);
    }
    private async Task MidiaAsync(ComandoMidia cmd) { try { if (!await ServicosAplicacao.Midia.ExecutarAsync(cmd)) MostrarToast("Inicie a reprodução no computador e tente novamente."); await AtualizarAsync(); } catch (Exception ex) { MostrarToast(ex.Message); } }
    private async Task AtualizarAsync()
    {
        if (_busy || !Ativo) return; _busy = true; try
        {
            var t = await ServicosAplicacao.Telemetria.ObterAsync(); if (!Ativo) return; _cpuGauge.Value = t.Cpu ?? double.NaN; _ramGauge.Value = t.Memoria ?? double.NaN; _cpuTrend.Add(t.Cpu); _ramTrend.Add(t.Memoria);
            var device = ServicosAplicacao.EstadoCelular; _device.Text = device?.Nome ?? "Nenhum celular conectado"; _connection.Text = device is null ? "Conecte o app pelo QR code" : device.Conexao + (device.Bateria.HasValue ? $" · {device.Bateria}% de bateria" : " · app autenticado");
            var m = await ServicosAplicacao.Midia.ObterEstadoAsync(); if (!Ativo) return; _song.Text = m.Disponivel ? m.Titulo : "Spotify"; _artist.Text = m.Disponivel ? m.Artista : "Inicie uma música no seu aplicativo de áudio.";
            if (m.Tocando) DefinirIcone(_reproducao, "Pausar", "M4 2 H8 V18 H4 Z M12 2 H16 V18 H12 Z");
            else DefinirIcone(_reproducao, "Reproduzir", "M4 2 L18 10 L4 18 Z");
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

