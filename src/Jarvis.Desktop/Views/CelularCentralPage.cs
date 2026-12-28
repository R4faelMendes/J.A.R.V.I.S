using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Jarvis.Desktop.Services;

namespace Jarvis.Desktop.Views.Pages;

public sealed class CelularCentralPage : PaginaBase
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CancellationTokenSource _life = new();
    private readonly Image _qr = new() { Width = 180, Height = 180, Stretch = Stretch.Uniform };
    private readonly TextBlock _pin = new() { FontSize = 30 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _expiry = new();
    private DateTimeOffset _expires, _retry;
    private bool _busy;
    private readonly Button _renovar = new() { Content = "Gerar novo código", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
    private void CopiarLink(string endereco)
    {
        try { Clipboard.SetText(endereco); MostrarToast("Link copiado."); }
        catch (System.Runtime.InteropServices.COMException) { MostrarToast("Não foi possível copiar o link. Tente novamente."); }
    }
    private TabControl? _abas;
    internal void MostrarPareamento()
    {
        if (_abas != null) _abas.SelectedIndex = 1;
    }

    public CelularCentralPage() : base("", "Dispositivos")
    {
        Loaded += async (_, _) => { _timer.Start(); await GerarAsync(); };
        Unloaded += (_, _) => { _timer.Stop(); _life.Cancel(); };
        _timer.Tick += async (_, _) => {
            var left = _expires - DateTimeOffset.UtcNow;
            _expiry.Text = left > TimeSpan.Zero ? $"Código · {left.Minutes:00}:{left.Seconds:00}" : "";
            if (left <= TimeSpan.Zero) { _pin.Text = ""; _qr.Source = null; }
            if (left < TimeSpan.FromSeconds(25) && DateTimeOffset.UtcNow >= _retry) await GerarAsync();
        };
    }

    protected override void Montar(Grid container)
    {
        _pin.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano");
        _expiry.SetResourceReference(TextBlock.ForegroundProperty, "TextoNevoa");
        var tabs = _abas = new TabControl();
        tabs.SetResourceReference(ForegroundProperty, "TextoGelo");
        container.Children.Add(tabs);
        var painel = new Jarvis.Desktop.Views.PainelAparelhoView(ServicosAplicacao.Aparelhos);
        tabs.Items.Add(new TabItem { Header = "Aparelho", Content = new ScrollViewer {
            Content = painel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });

        var pair = new Grid { Margin = new Thickness(20) };
        pair.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        pair.ColumnDefinitions.Add(new());
        pair.Children.Add(new Border { Background = Brushes.White, Padding = new Thickness(8),
            Child = _qr, VerticalAlignment = VerticalAlignment.Top });
        var details = new StackPanel { Margin = new Thickness(24, 0, 0, 0) };
        details.Children.Add(_pin); details.Children.Add(_expiry); details.Children.Add(_status);
        _renovar.Click += async (_, _) => await GerarAsync();
        details.Children.Add(_renovar);
        Grid.SetColumn(details, 1); pair.Children.Add(details);
        tabs.Items.Add(new TabItem { Header = "Parear", Content = pair });

        var network = new StackPanel { Margin = new Thickness(20) };
        network.Children.Add(new TextBlock { Text = "Endereço direto HTTPS", Margin = new Thickness(0, 0, 0, 8) });
        var address = new TextBox { Text = ServicosAplicacao.AcessoExterno.Endereco ?? "", MaxLength = 250 };
        network.Children.Add(address);
        var actions = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(-5, 14, -5, 14) };
        network.Children.Add(actions);
        Button Acao(string nome, string icone)
        {
            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(new TextBlock { Text = icone, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,9,0) });
            linha.Children.Add(new TextBlock { Text = nome, VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Content = linha, Margin = new Thickness(5,0,5,0), MinHeight = 46 };
            System.Windows.Automation.AutomationProperties.SetName(button, nome);
            actions.Children.Add(button);
            return button;
        }
        var save = Acao("Salvar endereço", "\uE74E");
        save.SetResourceReference(StyleProperty, "BotaoPrimario");
        save.Click += (_, _) => { try { ServicosAplicacao.AcessoExterno.Salvar(address.Text); MostrarToast("Endereço salvo."); } catch (Exception ex) { MostrarToast(ex.Message); } };
        var install = ServicosAplicacao.ConexaoCelular.ObterInstalacao();
        var copy = Acao("Copiar link do Android", "\uE8C8");
        copy.Click += (_, _) => { CopiarLink(install.Url); };
        var test = Acao("Testar conexão", "\uE701");
        var result = new TextBlock { TextWrapping = TextWrapping.Wrap };
        test.Click += async (_, _) => { test.IsEnabled = false; result.Text = "Verificando a conexão…"; try {
            var items = await ServicosAplicacao.Diagnostico.VerificarAsync(_life.Token);
            result.Text = string.Join("\n", items.Where(i => i.Nome is "Servidor local" or "Dados protegidos").Select(i => i.Nome + " · " + (i.Ok ? "OK" : i.Detalhe)));
        } catch (OperationCanceledException) { result.Text = "Verificação cancelada."; } catch (Exception ex) { result.Text = ex.Message; } finally { test.IsEnabled = true; } };
        network.Children.Add(result);
        tabs.Items.Add(new TabItem { Header = "Conexão", Content = network });

        var installPanel = new StackPanel { Margin = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Left };
        var installQr = new Image { Width = 180, Height = 180, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(installQr, BitmapScalingMode.NearestNeighbor);
        using (var stream = new MemoryStream(ServicosAplicacao.ConexaoCelular.ObterQrInstalacao(install.Url)))
        {
            var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); installQr.Source = bitmap;
        }
        installPanel.Children.Add(new Border { Background = Brushes.White, Padding = new Thickness(8), Child = installQr });
        var copyInstall = new Button { Content = "Copiar link", Margin = new Thickness(0, 8, 0, 0) };
        copyInstall.Click += (_, _) => { CopiarLink(install.Url); };
        installPanel.Children.Add(copyInstall);
        tabs.Items.Add(new TabItem { Header = "Instalar no Android", Content = installPanel });

        var access = new StackPanel { Margin = new Thickness(20) };
        void Refresh() {
            access.Children.Clear();
            var pairs = ServicosAplicacao.CredenciaisCelulares.Listar();
            if (pairs.Length == 0) access.Children.Add(new TextBlock { Text = "Nenhum celular pareado." });
            foreach (var par in pairs) {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var revoke = new Button { Content = "Revogar acesso", Style = (Style)FindResource("BotaoPerigo") }; DockPanel.SetDock(revoke, Dock.Right);
                revoke.Click += (_, _) => {
                    if (MessageBox.Show($"Revogar o acesso de {par.Nome}?", "Jarvis", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                    try { ServicosAplicacao.CredenciaisCelulares.Revogar(par.Id); Refresh(); } catch (IOException ex) { MostrarToast(ex.Message); }
                };
                row.Children.Add(revoke); row.Children.Add(new TextBlock { Text = par.Nome, VerticalAlignment = VerticalAlignment.Center }); access.Children.Add(row);
            }
        }
        Refresh(); tabs.Items.Add(new TabItem { Header = "Acessos", Content = new ScrollViewer { Content = access } });
    }

    private async Task GerarAsync()
    {
        if (_busy || _life.IsCancellationRequested) return;
        _busy = true; _renovar.IsEnabled = false; _retry = DateTimeOffset.UtcNow.AddSeconds(15);
        try {
            var pair = await ServicosAplicacao.ConexaoCelular.CriarPareamentoAsync(_life.Token);
            if (_life.IsCancellationRequested) return;
            using var stream = new MemoryStream(pair.Png);
            var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream; image.EndInit(); image.Freeze(); _qr.Source = image;
            _pin.Text = pair.Codigo[..3] + " " + pair.Codigo[3..];
            _status.Text = pair.Ip + " · " + pair.Porta; _expires = pair.Expira;
        } catch (OperationCanceledException) { }
        catch (Exception)
        {
            _qr.Source = null;
            _pin.Text = "";
            _expires = DateTimeOffset.MinValue;
            _expiry.Text = "";
            _status.Text = "Não foi possível gerar o código. Verifique a conexão e tente novamente.";
        }
        finally { _busy = false; _renovar.IsEnabled = true; }
    }
}
