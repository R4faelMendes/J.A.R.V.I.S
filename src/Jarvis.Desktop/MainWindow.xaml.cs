// JARVIS Desktop — shell: menu lateral arredondado, troca de páginas, feedback sonoro e visual.
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Jarvis.Core;
using Jarvis.Desktop.Services;
using Jarvis.Desktop.ViewModels;
using Jarvis.Desktop.Views.Pages;

namespace Jarvis.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private DispatcherTimer? _toastTimer;
    private DispatcherTimer? _celularTimer;

    public MainWindow()
    {
        InitializeComponent();
        _ = new WindowFrameService(this);
        StateChanged += (_, _) => AtualizarBotaoJanela();
        Loaded += (_, _) => AtualizarBotaoJanela();
        DataContext = _vm;

        AtualizarUsuario();
        ConfiguracaoApp.ConfiguracoesAlteradas += AoAlterarConfiguracao;

        BarraLateral.Navegar += (_, p) => NavegarPara(p);

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.PaginaAtual))
            {
                AtualizarConteudo(_vm.PaginaAtual);
                SincronizarMedidores();
            }
            if (e.PropertyName == nameof(MainViewModel.EstadoReator))
            {
                RotuloEstado.Text = Rotulo(_vm.EstadoReator);
                SincronizarMedidores();
            }
        };

        AtualizarConteudo(PageType.Nucleo);
        if (Environment.GetCommandLineArgs().Contains("--emails")) NavegarPara(PageType.Emails);
        IniciarVoz();
        InputBindings.Add(new System.Windows.Input.KeyBinding(_vm.AtivarEscutaCommand,
            System.Windows.Input.Key.Space, System.Windows.Input.ModifierKeys.Control));
        IniciarMonitorCelular();
        ServicosAplicacao.Jogo.Alterado += SincronizarHud;
    }

    private Views.JogoHudWindow? _hud;
    private void SincronizarHud(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        if (_fechando) return;
        var jogo = ServicosAplicacao.Jogo;
        SincronizarMedidores();
        if (!jogo.Ativo) { _hud?.Close(); return; }
        if (_hud is not null) return;
        _hud = new Views.JogoHudWindow(ServicosAplicacao.InstrumentacaoJogo);
        _hud.Closed += (_, _) =>
        {
            _hud = null;
            if (jogo.Ativo) _ = jogo.DesativarAsync();
        };
        _hud.Show();
    });

    private void AtualizarUsuario()
    {
        _vm.ModoEconomico = ConfiguracaoApp.ModoEconomico;
        TxtNomeTop.Text = ConfiguracaoApp.NomeUsuario;
        TxtIniciaisTop.Text = ConfiguracaoApp.IniciaisUsuario;
    }

    private void IniciarMonitorCelular()
    {
        _celularTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _celularTimer.Tick += (_, _) => AtualizarStatusCelular();
        StateChanged += (_, _) => SincronizarMedidores();
        IsVisibleChanged += (_, _) => SincronizarMedidores();
        SincronizarMedidores();
    }

    private bool PodeAtualizarInterface => !_fechando && IsVisible && WindowState != WindowState.Minimized;

    private void SincronizarMedidores()
    {
        if (!PodeAtualizarInterface)
        {
            _celularTimer?.Stop();
            _medidor?.Stop();
            return;
        }

        if (_celularTimer is { IsEnabled: false })
        {
            AtualizarStatusCelular();
            _celularTimer.Start();
        }
        if (_medidor is not null)
        {
            // Só o reator e a barra de voz consomem amostras. A escuta continua independente.
            if ((_vm.PaginaAtual != PageType.Nucleo && !BarraVoz.IsVisible) ||
                _vm.EstadoReator is not (ReactorState.Ouvindo or ReactorState.Falando))
            {
                _medidor.Stop();
                _vm.NivelAudio = 0;
                return;
            }
            _medidor.Interval = TimeSpan.FromMilliseconds(
                ServicosAplicacao.Jogo.Ativo || ConfiguracaoApp.ModoEconomico ? 250 : _vm.EstadoReator == ReactorState.Falando ? 33 : 100);
            if (!_medidor.IsEnabled)
            {
                AtualizarNivelAudio();
                _medidor.Start();
            }
        }
    }

    private void AtualizarStatusCelular()
    {
        Horario.Text = DateTime.Now.ToString("dd MMM  ·  HH:mm", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        var celular = ServicosAplicacao.CelularOnline;
        var texto = celular is null ? "Celular desconectado" : $"{celular} conectado";
        if (TxtStatusCelular.Text == texto) return;

        TxtStatusCelular.Text = texto;
        DotStatus.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, celular is null ? "TextoNevoa" : "CorVerde");
        TxtStatusCelular.SetResourceReference(TextBlock.ForegroundProperty, celular is null ? "TextoGelo" : "CorVerde");
    }

    private void AtualizarConteudo(PageType pagina)
    {
        BarraLateral.PaginaAtual = pagina;
        TemaDesktop.Aplicar(BarraLateral);

        AreaConteudo.Content = FabricaPaginas.Criar(
            pagina,
            navegar: NavegarPara,
            toast: MostrarToast,
            falar: FalarTexto
        );
        if (AreaConteudo.Content is NucleoPage inicio)
            inicio.AbrirEmail += id =>
            {
                NavegarPara(PageType.Emails);
                if (AreaConteudo.Content is EmailsPage destino) destino.AbrirMensagem(id);
            };
        if (AreaConteudo.Content is EmailsPage emails)
        {
            emails.OuvirResumo = LerResumoAsync;
            emails.AoDesconectar = () => { if (_vm.ResumoEmails != null) _vm.MostrarResposta(""); };
        }
        if (!ConfiguracaoApp.ReduzirAnimacoes && !ConfiguracaoApp.ModoEconomico)
            AreaConteudo.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
    }

    internal void MostrarDetalhes(PageType pagina)
    {
        if (pagina == PageType.Apps && AreaConteudo.Content is AppsPage apps) apps.MostrarJanelas();
        if (pagina == PageType.Celular && AreaConteudo.Content is CelularCentralPage celular) celular.MostrarPareamento();
    }

    public void NavegarPara(PageType pagina)
    {
        _vm.PaginaAtual = pagina;
    }

    public void MostrarToast(string mensagem)
    {
        if (ConfiguracaoApp.ModoDiscretoAtivo) return;
        Dispatcher.Invoke(() =>
        {
            ToastTexto.Text = mensagem;
            ToastContainer.Visibility = Visibility.Visible;
            _toastTimer?.Stop();
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _toastTimer.Tick += (_, _) =>
            {
                ToastContainer.Visibility = Visibility.Collapsed;
                _toastTimer.Stop();
            };
            _toastTimer.Start();
        });
    }

    private Task LerResumoAsync(CaixaEntrada caixa) =>
        _motor?.FalarAsync(ResumoCaixaEntrada.ParaFala(caixa), false, caixa) ?? Task.CompletedTask;

    public void FalarTexto(string texto)
    {
        _motor?.Falar(texto);
    }

    private void Interromper_Click(object sender, RoutedEventArgs e) => _motor?.Interromper();
    private void AtualizarBotaoJanela()
    {
        var maximizada = WindowState == WindowState.Maximized;
        var nome = maximizada ? "Restaurar janela" : "Maximizar";
        TamanhoJanela.ToolTip = nome;
        System.Windows.Automation.AutomationProperties.SetName(TamanhoJanela, nome);
        IconeTamanho.Data = Geometry.Parse(maximizada ? "M2 5 H9 V12 H2Z M5 5 V2 H12 V9 H9" : "M2 2 H12 V12 H2Z");
    }

    private void Minimizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Fechar_Click(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; Hide(); }
    public void DefinirEscuta(bool ligada)
    {
        _motor?.DefinirEscuta(ligada);
        if (ligada && ConfiguracaoApp.WakeWordAtiva) _ = AtivarMicrofoneAsync(aguardarNome: true);
    }
    private void AtivarMicrofone_Click(object sender, RoutedEventArgs e) => _vm.AtivarEscutaCommand.Execute(null);

    private MotorVoz? _motor;
    private DispatcherTimer? _medidor;

    private static string LocalizarModelos()
    {
        return ServicosAplicacao.PreparacaoVoz.Pasta;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint mod, uint vk);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(nint hWnd, int id);

    private readonly CancellationTokenSource _vidaJanela = new();
    private Task? _inicioVoz;
    private Task? _abrindoMicrofone;
    private async Task AtivarMicrofoneAsync(bool aguardarNome = false)
    {
        if (_motor is null || _fechando) return;
        try
        {
            if (!_motor.Voz.MicrofoneLigado)
            {
                if (!aguardarNome) _motor.AtivarEscutaPorTecla();
                return;
            }
            if (!_motor.MicrofonePronto && _abrindoMicrofone is not { IsCompleted: false })
            {
                _abrindoMicrofone = Task.Run(_motor.Iniciar, _vidaJanela.Token);
            }
            if (_abrindoMicrofone is not null) await _abrindoMicrofone;
            if (!_fechando && !aguardarNome) _motor.AtivarEscutaPorTecla();
        }
        catch (Exception ex)
        {
            _vm.EstadoReator = ReactorState.Repouso;
            MotorVoz.RegistrarVoz("inicio-microfone", ex.GetType().Name);
        }
    }
    private bool _fechando;
    private void AoAlterarConfiguracao(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        AtualizarUsuario();
        SincronizarMedidores();
    });

    private void AtualizarNivelAudio() => _vm.NivelAudio = _motor!.NivelAudio;
    private void IniciarVoz()
    {
        _motor = new MotorVoz(LocalizarModelos(), ServicosAplicacao.Email, ServicosAplicacao.Midia, ServicosAplicacao.Apps);
        _motor.Transcricao += (_, t) => { if (!_fechando) Dispatcher.InvokeAsync(() => _vm.MostrarResposta(t)); };
        _motor.EstadoMudou += (_, e) => { if (!_fechando) Dispatcher.InvokeAsync(() => _vm.EstadoReator = e); };
        _motor.SolicitouNavegacao += (_, p) => { if (!_fechando) Dispatcher.InvokeAsync(() => NavegarPara(p)); };
        _motor.ComandoConcluido += (_, item) => {
            try { ServicosAplicacao.Historico.Registrar(item.Comando, item.Resposta, item.Origem); }
            catch (Exception ex) { MotorVoz.RegistrarVoz("historico-erro", ex.GetType().Name); }
        };
        _motor.RespostaPronta += (_, t) => { if (!_fechando) Dispatcher.InvokeAsync(() => _vm.MostrarResposta(t.Texto, t.Caixa)); };
        _vm.PedidoEscutaTecla += async (_, _) => await AtivarMicrofoneAsync();
        Loaded += (_, _) =>
        {

            _medidor = new DispatcherTimer(DispatcherPriority.Background);
            _medidor.Tick += (_, _) => AtualizarNivelAudio();
            SincronizarMedidores();

            _inicioVoz = InicializarServicosAsync();
        };
        Closed += (_, _) =>
        {
            MotorVoz.RegistrarVoz("encerramento", "janela");
            ServicosAplicacao.Jogo.Alterado -= SincronizarHud;
            _hud?.Close();
            _fechando = true; _vidaJanela.Cancel(); _motor.PararFala();

            _medidor?.Stop(); _toastTimer?.Stop(); _celularTimer?.Stop();
            ConfiguracaoApp.ConfiguracoesAlteradas -= AoAlterarConfiguracao;
            var pendentes = Task.WhenAll(_inicioVoz ?? Task.CompletedTask, _abrindoMicrofone ?? Task.CompletedTask);
            if (!pendentes.IsCompleted) _ = pendentes.ContinueWith(_ => _motor.Dispose());
            else _motor.Dispose();
            MotorVoz.RegistrarVoz("encerramento", "voz liberada");
        };
    }
    private async Task InicializarServicosAsync()
    {
        try
        {
            if (Environment.GetCommandLineArgs().Contains("--startup")) await Task.Delay(6000, _vidaJanela.Token);
            // A ativação por nome só abre a escuta. O atalho inicia um comando sem a palavra de ativação.
            if (ConfiguracaoApp.WakeWordAtiva) await AtivarMicrofoneAsync(aguardarNome: true);
            if (!_fechando && ConfiguracaoApp.LerEmailsAoAbrir && ServicosAplicacao.Email.Conectado)
            {
                try
                {
                    var caixa = await ServicosAplicacao.Email.SincronizarAsync(_vidaJanela.Token);
                    await LerResumoAsync(caixa);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { if (!_fechando) MostrarToast("E-mails: " + ex.Message); }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { MotorVoz.RegistrarVoz("inicio-erro", ex.GetType().Name); }
    }
    private nint HotkeyHook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (msg == WM_HOTKEY)
        {
            _vm.AtivarEscutaCommand.Execute(null);
            handled = true;
        }
        return nint.Zero;
    }

    private static string Rotulo(ReactorState e) => e switch
    {
        ReactorState.Repouso => "Diga Jarvis. Estou ouvindo.",
        ReactorState.Ouvindo => "Ouvindo...",
        ReactorState.Pensando => "Pensando...",
        ReactorState.Falando => "Falando...",
        ReactorState.Alerta => "Alerta",
        ReactorState.Mudo => "Mudo",
        ReactorState.Economico => "Econômico",
        _ => "Em repouso",
    };
}
