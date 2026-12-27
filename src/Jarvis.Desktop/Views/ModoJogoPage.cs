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
    private readonly HashSet<string> _fanIds = new();
    private StackPanel _fans = null!;
    private TextBlock _hardware = null!;
    private readonly TelemetryTrend _cpu = new(), _gpu = new();
    private bool _busy;
    private bool _sensoresVisiveis;
    private Action? _sincronizar;
    private Button _gravar = null!;
    private JogoHudWindow? _hud;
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
        var hud = new Button { Content = "Abrir HUD de sensores", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
        hud.Click += (_, _) => { if (_hud?.IsVisible == true) { _hud.Activate(); return; } _hud = new JogoHudWindow(ServicosAplicacao.InstrumentacaoJogo); _hud.Show(); }; stack.Children.Add(hud);
        var record = _gravar = new Button { Content = "Registrar sessão de desempenho", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) }; stack.Children.Add(record);
        record.Click += (_, _) => {
            if (!_registrando) { _registro.Clear(); _registrando = true; record.Content = "Parar e exportar CSV"; return; }

            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "Registro de desempenho (*.csv)|*.csv", FileName = "jarvis-desempenho-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv" };
            if (dialog.ShowDialog() != true) return;
            static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
            try { var lines = new List<string> { "instante;sensor;valor;unidade" }; foreach (var sample in _registro) foreach (var sensor in sample.Sensores) lines.Add($"{sample.Instante:O};{Quote(sensor.Nome)};{sensor.Valor?.ToString(System.Globalization.CultureInfo.InvariantCulture)};{Quote(sensor.Unidade)}"); System.IO.File.WriteAllLines(dialog.FileName, lines, new System.Text.UTF8Encoding(true)); _registrando = false; record.Content = "Registrar sessão de desempenho"; MostrarToast("Sessão exportada."); } catch (Exception ex) { MostrarToast(ex.Message); }
        };
        _fans = new StackPanel(); stack.Children.Add(CriarCardVidro("Ventilação da GPU", _fans));
        _fans.Children.Add(DiagnosticoPage.Label("Procurando controles de ventoinha disponibilizados pelo hardware…"));
    }
    private async Task Atualizar()
    {
        if (_busy || _life.IsCancellationRequested) return;
        _sincronizar?.Invoke();
        if (!_registrando && (!_sensoresVisiveis || !IsVisible || Window.GetWindow(this)?.WindowState == WindowState.Minimized)) return;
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
            if (sample.Ventoinhas.Count == 0 && _fanIds.Count == 0) { _fans.Children.Clear(); _fans.Children.Add(DiagnosticoPage.Label("Este driver não oferece controle de ventoinha ao Jarvis. O modo automático do fabricante permanece ativo.")); }
            foreach (var fan in sample.Ventoinhas) {
                if (!_fanIds.Add(fan.Id)) continue; if (_fanIds.Count == 1) _fans.Children.Clear();
                _fans.Children.Add(DiagnosticoPage.Label(fan.Nome)); var slider = new Slider { Minimum = Math.Max(25, fan.Minimo), Maximum = fan.Maximo, Value = Math.Max(40, fan.Minimo), TickFrequency = 5, IsSnapToTickEnabled = true }; _fans.Children.Add(slider);
                var row = new WrapPanel(); var apply = new Button { Content = "Aplicar velocidade selecionada", Margin = new Thickness(0, 0, 8, 8) }; var auto = new Button { Content = "Automático", Margin = new Thickness(0, 0, 0, 8) }; row.Children.Add(apply); row.Children.Add(auto); _fans.Children.Add(row);
                apply.Click += async (_, _) => { if (!ServicosAplicacao.Jogo.Ativo) { MostrarToast("Ative o modo de jogo antes de ajustar a ventilação."); return; } try { await ServicosAplicacao.InstrumentacaoJogo.DefinirVentoinhaAsync(fan.Id, (float)slider.Value); MostrarToast($"Ventoinha em {slider.Value:0}%. Ao sair do modo de jogo, o automático será restaurado."); } catch (Exception ex) { MostrarToast(ex.Message); } };
                auto.Click += async (_, _) => { try { await ServicosAplicacao.InstrumentacaoJogo.DefinirVentoinhaAsync(fan.Id, null); MostrarToast("Controle automático restaurado."); } catch (Exception ex) { MostrarToast(ex.Message); } };
            }
        } catch (OperationCanceledException) { } catch (Exception ex) { _hardware.Text = ex.Message; } finally { _busy = false; }
    }
    protected override void Montar(Grid container)
    {
        IModoJogo jogo = ServicosAplicacao.Jogo;
        var stack = new StackPanel();
        var monitor = new StackPanel();
        Monitor(monitor);
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Controle", Content = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        tabs.Items.Add(new TabItem { Header = "Sensores", Content = new ScrollViewer { Content = monitor, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        tabs.SelectionChanged += async (sender, e) =>
        {
            if (e.OriginalSource != tabs) return;
            _sensoresVisiveis = tabs.SelectedIndex == 1;
            if (_sensoresVisiveis && IsLoaded) await Atualizar();
        };
        var discreto = new CheckBox { Content = "Modo discreto: silenciar voz e avisos e reduzir animações", IsChecked = ConfiguracaoApp.ModoDiscretoJogo, IsEnabled = !jogo.Ativo, Margin = new Thickness(0, 8, 0, 8) };
        discreto.Click += (_, _) => { ConfiguracaoApp.ModoDiscretoJogo = discreto.IsChecked == true; ConfiguracaoApp.NotificarAlteracao(); };
        var topo = new DockPanel();
        var toggle = new Button { Style = (Style)FindResource("BotaoPrimario"), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(toggle, Dock.Right);
        topo.Children.Add(toggle);
        var resumo = new StackPanel { Margin = new Thickness(0,0,22,0) };
        var titulo = DiagnosticoPage.Label("", Theme.Gelo);
        titulo.FontSize = 24;
        var descricao = DiagnosticoPage.Label("");
        resumo.Children.Add(titulo);
        resumo.Children.Add(descricao);
        topo.Children.Add(resumo);
        stack.Children.Add(CriarCardVidro(conteudo: topo));
        var status = DiagnosticoPage.Label("");
        stack.Children.Add(status);
        stack.Children.Add(discreto);
        var lista = new WrapPanel();
        var opcoes = new List<CheckBox>();
        var atualizar = new Button { Content = "Atualizar lista", Margin = new Thickness(12,0,0,0) };
        var contagem = DiagnosticoPage.Label("");
        var linha = new DockPanel { Margin = new Thickness(0,8,0,12) };
        DockPanel.SetDock(atualizar, Dock.Right);
        linha.Children.Add(atualizar);
        linha.Children.Add(contagem);
        stack.Children.Add(linha);
        stack.Children.Add(CriarCardVidro("Aplicativos em segundo plano", lista));

        void Contar()
        {
            int marcados = opcoes.Count(c => c.IsChecked == true);
            contagem.Text = jogo.Ativo ? "Saia do modo de jogo para editar a seleção." :
                marcados == 0 ? "Nenhum aplicativo será fechado." : $"Processos a fechar ao ativar: {marcados}";
        }
        void Listar(bool manter)
        {
            var anteriores = opcoes.Where(c => manter && c.IsChecked == true).Select(c => (AppSegundoPlano)c.Tag).ToHashSet();
            lista.Children.Clear();
            opcoes.Clear();
            foreach (var app in jogo.ListarCandidatos())
            {
                var check = new CheckBox { Content = $"{app.Nome} · {app.Id}", Tag = app,
                    IsEnabled = !jogo.Ativo, IsChecked = anteriores.Contains(app), MinWidth = 205, Margin = new Thickness(0,4,20,4) };
                check.Click += (_, _) => Contar();
                opcoes.Add(check);
                lista.Children.Add(check);
            }
            if (opcoes.Count == 0) lista.Children.Add(DiagnosticoPage.Label("Nenhum aplicativo disponível para fechar."));
            Contar();
        }
        bool? ultimo = null;
        void Sincronizar()
        {
            if (ultimo == jogo.Ativo) return;
            ultimo = jogo.Ativo;
            titulo.Text = jogo.Ativo ? "Modo de jogo ativo" : "Modo de jogo desativado";
            titulo.SetResourceReference(TextBlock.ForegroundProperty, jogo.Ativo ? "AcaoCiano" : "TextoGelo");
            descricao.Text = jogo.Ativo ? "Windows em alto desempenho. Ao sair, o Jarvis restaura o plano anterior."
                : "Ao ativar, o Windows prioriza o desempenho e o Jarvis reduz o consumo.";
            toggle.Content = jogo.Ativo ? "Desativar" : "Ativar modo de jogo";
            discreto.IsEnabled = !jogo.Ativo;
            status.Text = "";
            Listar(false);
        }
        _sincronizar = Sincronizar;
        Sincronizar();
        atualizar.Click += (_, _) => Listar(true);
        toggle.Click += async (_, _) =>
        {
            var selecionados = opcoes.Where(c => c.IsChecked == true).Select(c => (AppSegundoPlano)c.Tag).ToArray();
            if (!jogo.Ativo && selecionados.Length > 0)
            {
                var nomes = string.Join(", ", selecionados.Select(a => a.Nome).Distinct());
                if (MessageBox.Show($"Fechar {nomes}? Salve o trabalho antes de continuar.", "Modo de jogo",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            }
            toggle.IsEnabled = atualizar.IsEnabled = lista.IsEnabled = false;
            try
            {
                var resultado = jogo.Ativo ? await jogo.DesativarAsync() :
                    await jogo.AtivarAsync(selecionados.Select(a => a.Id).ToArray());
                Sincronizar();
                status.Text = resultado.Mensagem;
            }
            catch (Exception ex) { status.Text = ex.Message; }
            finally { toggle.IsEnabled = atualizar.IsEnabled = lista.IsEnabled = true; }
        };
        container.Children.Add(tabs);
    }
}
