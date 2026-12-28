using System.Windows;
using System.Windows.Controls;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;

public sealed class ModoJogoPage : PaginaBase
{
    private readonly System.Windows.Threading.DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CancellationTokenSource _life = new();
    private readonly Dictionary<string, TextBlock> _metrics = new();
    private TextBlock _hardware = null!;
    private readonly TelemetryTrend _cpu = new(), _gpu = new();
    private bool _busy;
    private Action? _sincronizar;
    private Button _gravar = null!;
    private bool _registrando;
    private readonly List<AmostraJogo> _registro = new();
    public ModoJogoPage() : base("CENTRAL DE DESEMPENHO", "Modo de jogo") {
        Loaded += async (_, _) => { _timer.Start(); await Atualizar(); }; _timer.Tick += async (_, _) => await Atualizar(); Unloaded += (_, _) => { _timer.Stop(); _life.Cancel(); };
    }
    private void Monitor(StackPanel stack)
    {
        _hardware = DiagnosticoPage.Label("Consultando sensores disponíveis…"); stack.Children.Add(_hardware);
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        foreach (var name in new[] { "CPU", "GPU", "RAM", "Temperatura GPU", "Clock GPU", "Ventoinha" }) {
            var body = new StackPanel(); body.Children.Add(DiagnosticoPage.Label(name));
            var text = new TextBlock { Text = "—", FontSize = 30, Margin = new Thickness(0, 4, 0, 8) }; text.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano"); body.Children.Add(text); _metrics[name] = text;
            var card = CriarCardVidro(conteudo: body); card.Margin = new Thickness(0, 0, 10, 10); card.CornerRadius = new CornerRadius(12); grid.Children.Add(card);
        }
        stack.Children.Add(grid);
        var legendas = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        legendas.Children.Add(DiagnosticoPage.Label("CPU · últimas 24 leituras"));
        legendas.Children.Add(DiagnosticoPage.Label("GPU · últimas 24 leituras"));
        stack.Children.Add(legendas);
        var graphs = new Grid { Height = 90, Margin = new Thickness(0, 8, 0, 20) }; graphs.ColumnDefinitions.Add(new()); graphs.ColumnDefinitions.Add(new()); _cpu.Margin = new Thickness(0, 0, 12, 0); Grid.SetColumn(_gpu, 1); graphs.Children.Add(_cpu); graphs.Children.Add(_gpu); stack.Children.Add(graphs);
        var record = _gravar;
        record.Click += (_, _) => {
            if (!_registrando) { _registro.Clear(); _registrando = true; record.Content = "Parar e exportar CSV"; return; }

            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "Registro de desempenho (*.csv)|*.csv", FileName = "jarvis-desempenho-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv" };
            if (dialog.ShowDialog() != true) return;
            static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
            try { var lines = new List<string> { "instante;sensor;valor;unidade" }; foreach (var sample in _registro) foreach (var sensor in sample.Sensores) lines.Add($"{sample.Instante:O};{Quote(sensor.Nome)};{sensor.Valor?.ToString(System.Globalization.CultureInfo.InvariantCulture)};{Quote(sensor.Unidade)}"); System.IO.File.WriteAllLines(dialog.FileName, lines, new System.Text.UTF8Encoding(true)); _registrando = false; record.Content = "Registrar sessão de desempenho"; MostrarToast("Sessão exportada."); } catch (Exception ex) { MostrarToast(ex.Message); }
        };
    }
    private async Task Atualizar()
    {
        if (_busy || _life.IsCancellationRequested) return;
        _sincronizar?.Invoke();
        if (!_registrando && (!IsVisible || Window.GetWindow(this)?.WindowState == WindowState.Minimized)) return;
        _busy = true;
        try {
            var sample = await ServicosAplicacao.InstrumentacaoJogo.LerAsync(_life.Token); if (_life.IsCancellationRequested) return;
            if (_registrando && _registro.Count < 3600)
            {
                _registro.Add(sample);
                _gravar.Content = _registro.Count == 3600 ? "Limite atingido · exportar CSV" : $"Parar e exportar CSV · {_registro.Count} leituras";
            }
            _hardware.Text = string.IsNullOrWhiteSpace(sample.Hardware) ? "Sensores de CPU/GPU não disponibilizados pelo driver. Contadores do Windows continuam disponíveis." : sample.Hardware;
            SensorJogo? Find(string name) => name switch { "Temperatura GPU" => sample.Sensores.FirstOrDefault(s => s.Nome.StartsWith("GPU · ") && s.Unidade == "°C"), "Clock GPU" => sample.Sensores.FirstOrDefault(s => s.Nome.StartsWith("GPU · ") && s.Unidade == "MHz"), "Ventoinha" => sample.Sensores.FirstOrDefault(s => s.Nome.StartsWith("GPU · ") && s.Unidade == "RPM"), _ => sample.Sensores.FirstOrDefault(s => s.Nome == name) };
            foreach (var (name, label) in _metrics) { var s = Find(name); label.Text = s?.Valor is { } value ? $"{value:0.#} {s.Unidade}" : "—"; }
            _cpu.Add(Find("CPU")?.Valor); _gpu.Add(Find("GPU")?.Valor);
        } catch (OperationCanceledException) { } catch (Exception ex) { _hardware.Text = ex.Message; } finally { _busy = false; }
    }
    protected override void Montar(Grid container)
    {
        var jogo = ServicosAplicacao.Jogo;
        var painel = new StackPanel();
        var botoes = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        var ativar = new Button { Style = (Style)Application.Current.Resources["BotaoPrimario"], Margin = new Thickness(0, 0, 10, 0) };
        _gravar = new Button { Content = "Registrar sessão" };
        botoes.Children.Add(ativar);
        botoes.Children.Add(_gravar);
        painel.Children.Add(botoes);
        painel.Children.Add(DiagnosticoPage.Label("O HUD mostra os sensores sobre o jogo em janela ou tela cheia sem bordas. Arraste-o para mudar de posição."));
        _sincronizar = () => ativar.Content = jogo.Ativo ? "Fechar HUD" : "Abrir HUD";
        _sincronizar();
        ativar.Click += async (_, _) =>
        {
            if (jogo.Ativo) await jogo.DesativarAsync();
            else await jogo.AtivarAsync();
            _sincronizar();
        };
        Monitor(painel);
        container.Children.Add(new ScrollViewer { Content = painel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
