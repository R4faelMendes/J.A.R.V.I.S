using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Jarvis.Core;
namespace Jarvis.Desktop.Views;

public sealed class JogoHudWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CancellationTokenSource _life = new();
    private readonly Dictionary<string, TextBlock> _valores = new();
    private bool _busy;

    public JogoHudWindow(IInstrumentacaoJogo monitor)
    {
        Title = "Jarvis · HUD de desempenho";
        Width = 244;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowActivated = false;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Left = SystemParameters.WorkArea.Right - Width - 20;
        Top = SystemParameters.WorkArea.Top + 24;

        var painel = new StackPanel();
        var moldura = new Border
        {
            Child = painel, CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 6, 14, 13),
            BorderThickness = new Thickness(1), Opacity = .96
        };
        moldura.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo");
        moldura.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
        Content = moldura;
        var topo = new DockPanel();
        var fechar = new Button { Content = "×", Width = 36, Padding = new Thickness(0), FontSize = 18, ToolTip = "Fechar HUD" };
        System.Windows.Automation.AutomationProperties.SetName(fechar, "Fechar HUD");
        fechar.Click += (_, _) => Close();
        DockPanel.SetDock(fechar, Dock.Right);
        topo.Children.Add(fechar);
        var titulo = new TextBlock
        {
            Text = "J A R V I S    /    HUD", Cursor = Cursors.SizeAll, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Stretch, Padding = new Thickness(0, 10, 0, 10), Background = Brushes.Transparent
        };
        titulo.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano");
        titulo.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        topo.Children.Add(titulo);
        painel.Children.Add(topo);

        foreach (var nome in new[] { "CPU", "GPU", "RAM", "Temperatura CPU", "Temperatura GPU", "Clock GPU", "Potência GPU", "Ventoinha GPU" })
        {
            var linha = new DockPanel { Margin = new Thickness(0, 5, 0, 0) };
            var legenda = new TextBlock { Text = nome };
            legenda.SetResourceReference(TextBlock.ForegroundProperty, "TextoNevoa");
            var valor = new TextBlock { Text = "—", TextAlignment = TextAlignment.Right, FontSize = 15, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold };
            valor.SetResourceReference(TextBlock.ForegroundProperty, "TextoGelo");
            _valores[nome] = valor;
            linha.Children.Add(legenda);
            linha.Children.Add(valor);
            painel.Children.Add(linha);
        }

        async Task Atualizar()
        {
            if (_busy || _life.IsCancellationRequested) return;
            _busy = true;
            try
            {
                var leitura = await monitor.LerAsync(_life.Token);
                if (_life.IsCancellationRequested) return;
                foreach (var (nome, campo) in _valores)
                {
                    var sensor = leitura.Localizar(nome);
                    campo.Text = sensor?.Valor is { } n ? $"{n:0.#} {sensor.Unidade}" : "—";
                }
            }
            catch (OperationCanceledException) { }
            catch { foreach (var campo in _valores.Values) campo.Text = "—"; }
            finally { _busy = false; }
        }
        Loaded += async (_, _) => { _timer.Start(); await Atualizar(); };
        _timer.Tick += async (_, _) => await Atualizar();
        Closed += (_, _) => { _timer.Stop(); _life.Cancel(); };
    }
}
