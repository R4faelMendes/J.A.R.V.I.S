using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Jarvis.Core;
using Jarvis.Desktop.Services;
using System.Windows.Automation;

namespace Jarvis.Desktop.Views.Pages;

public sealed class EmailsPage : PaginaBase
{
    public Func<CaixaEntrada, Task>? OuvirResumo { get; set; }
    public Action? AoDesconectar { get; set; }
    private readonly IEmailService _email = ServicosAplicacao.Email;
    private readonly CancellationTokenSource _vida = new();
    private StackPanel _lista = null!, _detalhes = null!;
    private TextBlock _status = null!;
    private Button _conectar = null!, _sync = null!, _ler = null!, _sair = null!;
    private FrameworkElement _login = null!, _acoes = null!, _mensagens = null!;
    private TextBox _endereco = null!;
    private PasswordBox _senha = null!;
    private TextBlock _aviso = null!;
    private CaixaEntrada? _caixa;
    private string? _idSelecionado;
    public EmailResumo? MensagemSelecionada { get; private set; }
    private bool _ocupado;
    public EmailsPage() : base("CONEXÕES  /  GOOGLE", "Sua caixa de entrada")
    {
        Loaded += async (_, _) => { if (_email.Conectado) await AcaoAsync(SincronizarAsync); };
        Unloaded += (_, _) => { _senha.Clear(); _vida.Cancel(); };
    }
    private static TextBlock Texto(string t, int size = 13, string color = "#BBBBBB") => new()
    { Text = t, FontSize = size, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.Resources[color == Theme.CianoHolo ? "AcaoCiano" : color == Theme.Gelo ? "TextoGelo" : "TextoNevoa"], Margin = new Thickness(0, 0, 0, 10) };
    private Button Botao(string t, Func<Task> acao, bool primario = false)
    {
        var b = new Button { Content = t, Margin = new Thickness(0, 0, 10, 8), Style = (Style)Application.Current.Resources[primario ? "BotaoPrimario" : "BotaoSecundario"] };
        b.Click += async (_, _) => await AcaoAsync(acao); return b;
    }
    protected override void Montar(Grid container)
    {
        container.RowDefinitions.Add(new() { Height = GridLength.Auto });
        container.RowDefinitions.Add(new() { Height = GridLength.Auto });
        container.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        var topo = new StackPanel();

        var botoes = new WrapPanel();
        _acoes = topo;
        _sync = Botao("Sincronizar", SincronizarAsync);
        _ler = Botao("Ouvir resumo", () => { if (_caixa is not null) _ = OuvirResumo?.Invoke(_caixa); return Task.CompletedTask; });
        _sair = Botao("Desconectar", async () => { try { await _email.DesconectarAsync(_vida.Token); _idSelecionado = null; AoDesconectar?.Invoke(); } finally { Limpar(); } _status.Text = "Conta desconectada."; });
        botoes.Children.Add(_sync); botoes.Children.Add(_ler); botoes.Children.Add(_sair); topo.Children.Add(botoes);
        var auto = new CheckBox { Content = "Ler os cinco assuntos mais recentes ao abrir o Jarvis", IsChecked = ConfiguracaoApp.LerEmailsAoAbrir, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 6, 0, 14) };
        auto.Click += (_, _) => { ConfiguracaoApp.LerEmailsAoAbrir = auto.IsChecked == true; ConfiguracaoApp.NotificarAlteracao(); };
        topo.Children.Add(auto);
        _status = Texto(_email.Conectado ? "Consultando sua caixa de entrada…" : "Conecte sua conta do Gmail para consultar suas mensagens."); topo.Children.Add(_status);
        container.Children.Add(topo);
        _login = CriarLogin();
        Grid.SetRowSpan(_login, 3);
        container.Children.Add(_login);
        var colunas = new Grid();
        _mensagens = colunas;
        colunas.ColumnDefinitions.Add(new() { Width = new GridLength(1.1, GridUnitType.Star) }); colunas.ColumnDefinitions.Add(new() { Width = new GridLength(16) }); colunas.ColumnDefinitions.Add(new());
        _lista = new StackPanel(); _detalhes = new StackPanel();
        var painelLista = new Border { Style = (Style)Application.Current.Resources["PainelVidro"], Child = new ScrollViewer { Content = _lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        var painelDetalhes = new Border { Style = (Style)Application.Current.Resources["PainelVidro"], Child = new ScrollViewer { Content = _detalhes, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        Grid.SetColumn(painelDetalhes, 2); colunas.Children.Add(painelLista); colunas.Children.Add(painelDetalhes);
        Grid.SetRow(colunas, 2); container.Children.Add(colunas); Limpar(); AtualizarBotoes();
    }
    private FrameworkElement CriarLogin()
    {
        var painel = new StackPanel();
        painel.Children.Add(Texto("Conectar ao Gmail", 24, Theme.Gelo));
        painel.Children.Add(Texto("Ative a verificação em duas etapas no Google e crie uma senha de app para o Jarvis."));
        var link = Botao("Criar senha de app no Google ↗", () =>
        {
            ServicosAplicacao.AcessoExterno.AbrirPagina("https://myaccount.google.com/apppasswords");
            return Task.CompletedTask;
        });
        link.HorizontalAlignment = HorizontalAlignment.Left;
        link.Margin = new Thickness(0, 0, 0, 20);
        painel.Children.Add(link);
        painel.Children.Add(Texto("E-mail", 14, Theme.Gelo));
        _endereco = new TextBox { MaxLength = 254, Margin = new Thickness(0, 0, 0, 16) };
        AutomationProperties.SetName(_endereco, "E-mail");
        painel.Children.Add(_endereco);
        painel.Children.Add(Texto("Senha de app", 14, Theme.Gelo));
        _senha = new PasswordBox { Padding = new Thickness(12), FontSize = 16, Margin = new Thickness(0, 0, 0, 8) };
        _senha.SetResourceReference(BackgroundProperty, "PainelVidroEscuroFundo");
        _senha.SetResourceReference(ForegroundProperty, "TextoGelo");
        _senha.SetResourceReference(BorderBrushProperty, "BordaLinha");
        AutomationProperties.SetName(_senha, "Senha de app");
        painel.Children.Add(_senha);
        painel.Children.Add(Texto("Cole as 16 letras com ou sem espaços. Não use sua senha pessoal."));
        _conectar = Botao("Conectar", ConectarImapAsync, true);
        _conectar.Margin = new Thickness(0, 8, 0, 12);
        _conectar.IsDefault = true;
        painel.Children.Add(_conectar);
        _aviso = Texto("", 13, Theme.CianoHolo);
        painel.Children.Add(_aviso);
        var cartao = new Border { Style = (Style)Application.Current.Resources["PainelVidro"], MaxWidth = 480,
            Padding = new Thickness(24), Child = painel, VerticalAlignment = VerticalAlignment.Center };
        return new ScrollViewer { Content = cartao, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private async Task ConectarImapAsync()
    {
        _aviso.Text = "Conectando ao Gmail…";
        var senha = _senha.Password;
        _senha.Clear();
        try { await _email.ConectarSenhaAppAsync(_endereco.Text, senha, _vida.Token); }
        catch (ArgumentException ex) { _aviso.Text = ex.Message; return; }
        catch (InvalidOperationException ex) { _aviso.Text = ex.Message; return; }
        finally { senha = ""; }
        _vida.Token.ThrowIfCancellationRequested();
        _endereco.Clear();
        _aviso.Text = "";
        AtualizarBotoes();
        await SincronizarAsync();
    }
    private void Limpar()
    {
        MensagemSelecionada = null; _caixa = null; _lista.Children.Clear(); _detalhes.Children.Clear();
        _lista.Children.Add(Texto("Sua caixa de entrada aparecerá aqui.", 16, Theme.Gelo));
        _detalhes.Children.Add(Texto("Selecione um e-mail", 22, Theme.Gelo));
        _detalhes.Children.Add(Texto("Veja o remetente, o assunto e uma prévia. A leitura não altera o estado da mensagem no Gmail."));
    }
    private void AtualizarBotoes()
    {
        _login.Visibility = _email.Conectado ? Visibility.Collapsed : Visibility.Visible;
        _acoes.Visibility = _mensagens.Visibility = _email.Conectado ? Visibility.Visible : Visibility.Collapsed;
        _login.IsEnabled = !_ocupado;
        _sync.IsEnabled = _sair.IsEnabled = !_ocupado && _email.Conectado;
        _ler.IsEnabled = !_ocupado && _caixa?.Mensagens.Count > 0;
    }
    private async Task AcaoAsync(Func<Task> acao)
    {
        if (_ocupado || _vida.IsCancellationRequested) return;
        _ocupado = true; AtualizarBotoes();
        try { await acao(); }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            Limpar();
            if (_email.Conectado) _status.Text = "Falha ao acessar o Gmail. Verifique a conexão ou desconecte e entre novamente.";
            else _aviso.Text = "Não foi possível acessar o Google. Verifique sua conexão e tente novamente.";
        }
        finally { _ocupado = false; AtualizarBotoes(); }
    }
    private async Task SincronizarAsync()
    {
        _status.Text = "Sincronizando com o Gmail…";
        var caixa = await _email.SincronizarAsync(_vida.Token);
        _vida.Token.ThrowIfCancellationRequested();
        ExibirCaixa(caixa);
    }

    public void AbrirMensagem(string id)
    {
        _idSelecionado = id;
        if (_caixa != null) AtualizarSelecao();
    }

    public void ExibirCaixa(CaixaEntrada caixa)
    {
        _caixa = caixa; _lista.Children.Clear();
        _status.Text = $"Total: {caixa.Total}  ·  Não lidas: {caixa.NaoLidos}  ·  Exibidas: {caixa.Mensagens.Count}  ·  Atualização às {DateTime.Now:HH:mm}";
        if (caixa.Mensagens.Count == 0) _lista.Children.Add(Texto("Sua caixa de entrada está vazia.", 18, Theme.Gelo));
        foreach (var m in caixa.Mensagens)
        {
            var s = new StackPanel();
            s.Children.Add(Texto((m.NaoLido ? "●  " : "") + ResumoCaixaEntrada.NomeRemetente(m.Remetente), 12, m.NaoLido ? Theme.CianoHolo : Theme.Nevoa));
            s.Children.Add(Texto(string.IsNullOrWhiteSpace(m.Assunto) ? "Sem assunto" : m.Assunto, 15, Theme.Gelo));
            s.Children.Add(Texto(m.Data.ToLocalTime().ToString("dd/MM · HH:mm"), 11));
            var b = new Button { Content = s, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(14) };
            b.Tag = m;
            b.Click += (_, _) => AbrirMensagem(m.Id);
            _lista.Children.Add(b);
        }
        AtualizarSelecao();
    }

    private void AtualizarSelecao()
    {
        _detalhes.Children.Clear();
        var botoes = _lista.Children.OfType<Button>();
        var ativo = _idSelecionado is null ? botoes.FirstOrDefault()
            : botoes.FirstOrDefault(b => b.Tag is EmailResumo item && item.Id == _idSelecionado);
        foreach (var botao in botoes)
            botao.SetResourceReference(BorderBrushProperty, botao == ativo ? "AcaoCiano" : "BordaLinha");
        MensagemSelecionada = ativo?.Tag as EmailResumo;
        if (ativo == null || MensagemSelecionada is not { } m)
        {
            if (_idSelecionado != null)
                _detalhes.Children.Add(Texto("Este e-mail não está mais entre as mensagens recentes.", 16, Theme.Gelo));
            return;
        }
        _idSelecionado = m.Id;
        Dispatcher.InvokeAsync(() =>
        {
            if (!_vida.IsCancellationRequested && _idSelecionado == m.Id && ativo.IsLoaded) ativo.BringIntoView();
        }, System.Windows.Threading.DispatcherPriority.Loaded);
        _detalhes.Children.Add(Texto(m.NaoLido ? "Mensagem não lida" : "Mensagem lida", 11, Theme.CianoHolo));
        _detalhes.Children.Add(Texto(string.IsNullOrWhiteSpace(m.Assunto) ? "Sem assunto" : m.Assunto, 24, Theme.Gelo));
        _detalhes.Children.Add(Texto(m.Remetente + "\n" + m.Data.ToLocalTime().ToString("dd/MM/yyyy HH:mm")));
        _detalhes.Children.Add(Texto("Prévia", 11, Theme.CianoHolo));
        _detalhes.Children.Add(Texto(m.Previa, 15, Theme.Gelo));
        _detalhes.Children.Add(Botao("Ouvir prévia", () => { Falar($"De {m.Remetente}. {m.Assunto}. {m.Previa}"); return Task.CompletedTask; }));
    }
}
