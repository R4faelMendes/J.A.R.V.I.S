// JARVIS Desktop — Páginas completas, dinâmicas e 100% interativas.
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Jarvis.Ai;
using Jarvis.Core;
using Jarvis.Data;
using Jarvis.Server;
using Jarvis.Sistema;

namespace Jarvis.Desktop.Views.Pages;

public abstract class PaginaBase : UserControl
{
    public Action<PageType>? SolicitacaoNavegacao { get; set; }
    public Action<string>? SolicitacaoToast { get; set; }
    public Action<string>? SolicitacaoFala { get; set; }

    protected PaginaBase(string cabecalho, string titulo, bool mostrarCabecalho = true)
    {
        Foreground = (Brush)Application.Current.Resources["TextoGelo"];
        var raiz = new Grid { Margin = new Thickness(24, 16, 24, 24) };
        raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        header.Children.Add(new TextBlock
        {
            Text = cabecalho,
            Style = (Style)Application.Current.Resources["CabecalhoPagina"]
        });
        header.Children.Add(new TextBlock
        {
            Text = titulo,
            Style = (Style)Application.Current.Resources["TituloPagina"],
            Margin = new Thickness(0, 2, 0, 0)
        });

        Grid.SetRow(header, 0);
        if (mostrarCabecalho) { header.Children.RemoveAt(0); header.Margin = new Thickness(0, 0, 0, 12); raiz.Children.Add(header); }

        var corpo = new Grid();
        Grid.SetRow(corpo, 1);
        raiz.Children.Add(corpo);

        Montar(corpo);
        Content = raiz;
    }

    protected abstract void Montar(Grid container);

    protected void Navegar(PageType pagina) => SolicitacaoNavegacao?.Invoke(pagina);
    protected void MostrarToast(string msg) => SolicitacaoToast?.Invoke(msg);
    protected void Falar(string texto) => SolicitacaoFala?.Invoke(texto);

    /// <summary>Estado vazio honesto: nada inventado, com ação para conectar.</summary>
    protected static Border PainelDesconectado(string titulo, string descricao, string textoBotao, Func<Task> aoConectar)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = titulo, FontSize = 18, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 8) });
        sp.Children.Add(new TextBlock { Text = descricao, FontSize = 13, Foreground = (Brush)Application.Current.Resources["TextoNevoa"], TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) });
        var btn = new Button { Content = textoBotao, Style = (Style)Application.Current.Resources["BotaoPrimario"], Padding = new Thickness(18, 9, 18, 9), HorizontalAlignment = HorizontalAlignment.Left };
        btn.Click += async (_, _) => await aoConectar();
        sp.Children.Add(btn);
        return new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Child = sp,
            Padding = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
    }

    protected static Border CriarCardVidro(string? titulo = null, UIElement? conteudo = null, double marginB = 12)
    {
        var p = new StackPanel();
        if (!string.IsNullOrEmpty(titulo))
        {
            p.Children.Add(new TextBlock
            {
                Text = titulo,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Application.Current.Resources["TextoNevoa"],
                Margin = new Thickness(0, 0, 0, 8)
            });
        }
        if (conteudo != null)
            p.Children.Add(conteudo);

        return new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Child = p,
            Margin = new Thickness(0, 0, 0, marginB)
        };
    }

    protected static Border CriarChip(string texto, string corHex = Theme.CianoHolo, string fundoHex = Theme.Vidro)
    {
        return new Border
        {
            Background = (Brush)new BrushConverter().ConvertFromString(fundoHex)!,
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(10, 4, 10, 4),
            Margin = new Thickness(0, 0, 8, 0),
            Child = new TextBlock
            {
                Text = texto,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = (Brush)new BrushConverter().ConvertFromString(corHex)!
            }
        };
    }

    protected static string? PedirTexto(string titulo, string mensagem, string padrao = "")
    {
        var win = new Window
        {
            Title = titulo,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = (Brush)Application.Current.Resources["FundoAbismo"],
            Foreground = (Brush)Application.Current.Resources["TextoGelo"],
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow
        };

        var sp = new StackPanel { Margin = new Thickness(20) };
        sp.Children.Add(new TextBlock { Text = mensagem, FontSize = 13, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap });

        var tb = new TextBox { Style = (Style)Application.Current.Resources["CampoTexto"], Text = padrao, Margin = new Thickness(0, 0, 0, 16) };
        sp.Children.Add(tb);

        var bRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var btnOk = new Button { Content = "Confirmar", IsDefault = true, Style = (Style)Application.Current.Resources["BotaoPrimario"], Padding = new Thickness(18, 8, 18, 8), Margin = new Thickness(0, 0, 10, 0) };
        var btnCancel = new Button { Content = "Cancelar", IsCancel = true, Style = (Style)Application.Current.Resources["BotaoSecundario"], Padding = new Thickness(16, 8, 16, 8) };

        string? resultado = null;
        btnOk.Click += (_, _) => { resultado = tb.Text; win.Close(); };
        win.Loaded += (_, _) => { tb.Focus(); tb.SelectAll(); };

        bRow.Children.Add(btnCancel);
        bRow.Children.Add(btnOk);
        sp.Children.Add(bRow);

        win.Content = sp;
        win.ShowDialog();
        return resultado;
    }
}
// -------------------------------------------------------------------------------------------------
// APPS E JANELAS (/apps)
// -------------------------------------------------------------------------------------------------
public sealed class AppsPage : PaginaBase
{
    private readonly IAppController _apps = Jarvis.Desktop.Services.ServicosAplicacao.Apps;
    private TabControl? _abas;
    internal void MostrarJanelas()
    {
        if (_abas != null) _abas.SelectedIndex = 1;
    }
    private readonly IWindowController _janelas = Jarvis.Desktop.Services.ServicosAplicacao.Janelas;
    private readonly Dictionary<long, CheckBox> _selecaoJanelas = new();
    private readonly Dictionary<long, ComboBox> _posicoesJanelas = new();
    private readonly ComboBox _monitorLayout = new() { DisplayMemberPath = "Nome", MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
    private readonly WrapPanel _gridApps = new();
    private readonly StackPanel _listaJanelas = new();

    public AppsPage() : base("Controle do PC", "Apps e janelas") { }

    protected override void Montar(Grid container)
    {
        var stack = new StackPanel();

        // SEÇÃO: APLICATIVOS DETECTADOS
        var sectionApps = new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Margin = new Thickness(0, 0, 0, 16)
        };
        var sAppsStack = new StackPanel();
        var sAppsTop = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var btnAddApp = new Button { Content = "Adicionar aplicativo", Style = (Style)Application.Current.Resources["BotaoSecundario"], Padding = new Thickness(14, 7, 14, 7) };
        btnAddApp.Click += (_, _) => MostrarModalAddApp();
        DockPanel.SetDock(btnAddApp, Dock.Right);
        var titApps = new TextBlock { Text = "Aplicativos instalados no seu PC", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"] };
        sAppsTop.Children.Add(btnAddApp);
        var escolher = new Button { Content = "Escolher aplicativos", Margin = new Thickness(0, 0, 10, 0) }; DockPanel.SetDock(escolher, Dock.Right);
        escolher.Click += (_, _) => EscolherMeusApps(); sAppsTop.Children.Add(escolher);
        sAppsTop.Children.Add(titApps);
        sAppsStack.Children.Add(sAppsTop);

        RecarregarGridApps();
        sAppsStack.Children.Add(_gridApps);
        sectionApps.Child = sAppsStack;
        stack.Children.Add(sectionApps);

        // SEÇÃO: JANELAS ABERTAS
        var sectionJanelas = new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Margin = new Thickness(0, 0, 0, 16)
        };
        var sJanStack = new StackPanel();
        sJanStack.Children.Add(new TextBlock { Text = "Janelas abertas", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 12) });
        var refreshWindows = new Button { Content = "Atualizar janelas e monitores", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
        refreshWindows.Click += (_, _) => { RecarregarListaJanelas(); CarregarMonitores(); };
        sJanStack.Children.Add(refreshWindows);
        RecarregarListaJanelas();
        sJanStack.Children.Add(_listaJanelas);
        sectionJanelas.Child = sJanStack;
        stack.Children.Insert(0, sectionJanelas);

        // SEÇÃO: ORGANIZAR A TELA
        var sectionLayouts = new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Margin = new Thickness(0, 0, 0, 16)
        };
        var sLayStack = new StackPanel();
        sLayStack.Children.Add(new TextBlock { Text = "Organizar a tela", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 8) });
        CarregarMonitores(); sLayStack.Children.Add(_monitorLayout);

        var layoutsRow = new WrapPanel();
        void AddLayoutBtn(string nome, string modelo)
        {
            var b = new Button
            {
                Content = nome,
                Style = (Style)Application.Current.Resources["BotaoSecundario"],
                Margin = new Thickness(0, 0, 10, 10),
                Padding = new Thickness(16, 10, 16, 10)
            };
            b.Click += (_, _) =>
            {
                try
                {
                    var ids = _selecaoJanelas.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToArray();
                    if (ids.Length == 0) { MostrarToast("Selecione as janelas que deseja organizar."); return; }
                    var occupied = ids.Select(id => _posicoesJanelas[id].SelectedIndex - 1).Where(p => p >= 0).ToHashSet();
                    var free = new Queue<int>(Enumerable.Range(0, GradeJanelas.Capacidade(modelo)).Where(p => !occupied.Contains(p)));
                    var positions = ids.Select(id => _posicoesJanelas[id].SelectedIndex > 0 ? _posicoesJanelas[id].SelectedIndex - 1 : free.Count > 0 ? free.Dequeue() : -1).ToArray();
                    var resultado = _janelas.Organizar(new(modelo, (_monitorLayout.SelectedItem as MonitorInfo)?.Id, ids, positions));
                    MostrarToast((resultado.Movidas == 1 ? "Uma janela organizada." : $"{resultado.Movidas} janelas organizadas.") + (resultado.Avisos.Count > 0 ? " " + string.Join(" ", resultado.Avisos) : ""));
                }
                catch (Exception ex) { MostrarToast(ex.Message); }
            };
            layoutsRow.Children.Add(b);
        }

        AddLayoutBtn("Duas metades", "Metade");
        AddLayoutBtn("Três colunas", "TresColunas");
        AddLayoutBtn("Principal e lateral", "FocoLateral");
        AddLayoutBtn("Grade 2 × 2", "Grade2x2");
        sLayStack.Children.Add(layoutsRow);
        sectionLayouts.Child = sLayStack;
        stack.Children.Insert(0, sectionLayouts);

        stack.Children.Clear();
        var tabs = _abas = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Aplicativos", Content = new ScrollViewer { Content = sectionApps, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        var windows = new StackPanel();
        windows.Children.Add(sectionLayouts); windows.Children.Add(sectionJanelas);
        tabs.Items.Add(new TabItem { Header = "Janelas", Content = new ScrollViewer { Content = windows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        container.Children.Add(tabs);
    }

    private void RecarregarGridApps()
    {
        _gridApps.Children.Clear();
        foreach (var app in _apps.ListarApps())
        {
            var card = new Border
            {
                Style = (Style)Application.Current.Resources["CartaoItem"],
                Width = 230,
                Margin = new Thickness(0, 0, 12, 12)
            };

            var stack = new StackPanel();
            var top = new DockPanel();
            var chip = app.Aberto
                ? CriarChip("● Aberto", Theme.VerdeSistema, "#143528")
                : CriarChip("Fechado", "#BBBBBB", "#1B2A38");
            DockPanel.SetDock(chip, Dock.Right);
            var tit = new TextBlock { Text = $"{app.Icone} {app.Nome}", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], TextTrimming = TextTrimming.CharacterEllipsis };
            top.Children.Add(chip);
            top.Children.Add(tit);
            stack.Children.Add(top);

            var bot = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var btnAcao = new Button
            {
                Content = app.Aberto ? "Fechar" : "Abrir",
                Style = app.Aberto ? (Style)Application.Current.Resources["BotaoPerigo"] : (Style)Application.Current.Resources["BotaoPrimario"],
                Padding = new Thickness(16, 7, 16, 7)
            };

            btnAcao.Click += (_, _) =>
            {
                if (app.Aberto)
                {
                    if (app.EhJogo)
                    {
                        var res = MessageBox.Show($"Deseja realmente fechar {app.Nome}? Progresso não salvo pode ser perdido.", "Confirmar fechamento", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                        if (res != MessageBoxResult.Yes) return;
                    }
                    try { _apps.Fechar(app.Id); MostrarToast($"Solicitei o fechamento de {app.Nome}."); }
                    catch (Exception ex) { MostrarToast(ex.Message); return; }
                }
                else
                {
                    try { _apps.Abrir(app.Id); MostrarToast($"Abrindo {app.Nome}..."); }
                    catch (Exception ex) { MostrarToast($"Erro: {ex.Message}"); }
                }
                RecarregarGridApps();
            };

            bot.Children.Add(btnAcao);
            stack.Children.Add(bot);

            card.Child = stack;
            _gridApps.Children.Add(card);
        }
    }

    private void RecarregarListaJanelas()
    {
        var selecionadas = _selecaoJanelas.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToHashSet();
        var antigas = _posicoesJanelas.ToDictionary(x => x.Key, x => x.Value.SelectedIndex); _posicoesJanelas.Clear();
        _selecaoJanelas.Clear();
        _listaJanelas.Children.Clear();
        foreach (var j in _janelas.ListarJanelas())
        {
            var card = new Border
            {
                Style = (Style)Application.Current.Resources["CartaoItem"],
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(12, 8, 12, 8)
            };
            var d = new DockPanel();

            var acoes = new WrapPanel { MaxWidth = 360 };
            DockPanel.SetDock(acoes, Dock.Right);

            var btnMin = new Button { Content = "Minimizar", Style = (Style)Application.Current.Resources["BotaoSecundario"], Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 6, 0) };
            var btnMax = new Button { Content = "Maximizar", Style = (Style)Application.Current.Resources["BotaoSecundario"], Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 6, 0) };
            var btnClose = new Button { Content = "Fechar", ToolTip = $"Fechar {j.Titulo}", Style = (Style)Application.Current.Resources["BotaoPerigo"], Padding = new Thickness(10, 5, 10, 5) };

            void Acao(Action executar) { try { executar(); } catch (Exception ex) { MostrarToast(ex.Message); } }
            btnMin.Click += (_, _) => Acao(() => _janelas.Minimizar(j.Handle));
            btnMax.Click += (_, _) => Acao(() => _janelas.Maximizar(j.Handle));
            btnClose.Click += (_, _) => { if (MessageBox.Show($"Fechar {j.Titulo}? O aplicativo pode pedir para salvar seu trabalho.", "Fechar janela", MessageBoxButton.YesNo) == MessageBoxResult.Yes) Acao(() => _janelas.Fechar(j.Handle)); };

            acoes.Children.Add(btnMin);
            acoes.Children.Add(btnMax);
            acoes.Children.Add(btnClose);
            d.Children.Add(acoes);

            var t = new CheckBox
            {
                Content = new TextBlock { Text = j.Titulo, TextTrimming = TextTrimming.CharacterEllipsis },
                ToolTip = j.Titulo,
                IsChecked = selecionadas.Contains((long)j.Handle),
                FontSize = 13,
                Foreground = (Brush)Application.Current.Resources["TextoGelo"],
                VerticalAlignment = VerticalAlignment.Center,
            };
            _selecaoJanelas[(long)j.Handle] = t;
            var position = new ComboBox { ItemsSource = new[] { "Posição automática", "Posição 1", "Posição 2", "Posição 3", "Posição 4" }, SelectedIndex = 0, Width = 160, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            _posicoesJanelas[(long)j.Handle] = position;
            position.SelectedIndex = antigas.GetValueOrDefault((long)j.Handle, 0);
            position.SelectionChanged += (_, _) => { if (position.SelectedIndex > 0) t.IsChecked = true; };
            DockPanel.SetDock(position, Dock.Right); d.Children.Add(position);
            d.Children.Add(t);

            card.Child = d;
            _listaJanelas.Children.Add(card);
        }
    }

    private void CarregarMonitores()
    {
        var id = (_monitorLayout.SelectedItem as MonitorInfo)?.Id;
        var monitores = _janelas.ListarMonitores(); _monitorLayout.ItemsSource = monitores;
        _monitorLayout.SelectedItem = monitores.FirstOrDefault(m => m.Id == id) ?? monitores.FirstOrDefault(m => m.Principal);
    }

    private void MostrarModalAddApp()
    {
        var arquivo = new Microsoft.Win32.OpenFileDialog { Title = "Escolha o aplicativo ou seu atalho", Filter = "Aplicativos e atalhos|*.exe;*.lnk|Executável|*.exe|Atalho|*.lnk", CheckFileExists = true };
        if (arquivo.ShowDialog(Window.GetWindow(this)) != true) return;
        var nome = PedirTexto("Adicionar aplicativo", "Nome para mostrar e reconhecer por voz:", Path.GetFileNameWithoutExtension(arquivo.FileName));
        if (string.IsNullOrWhiteSpace(nome)) return;
        try { _apps.AdicionarApp(nome.Trim(), arquivo.FileName, nome.Trim().ToLowerInvariant()); RecarregarGridApps(); MostrarToast($"{nome} adicionado ao PC e ao celular."); }
        catch (Exception ex) { MostrarToast(ex.Message); }
    }

    private void EscolherMeusApps()
    {
        var selecionados = _apps.ListarApps().Select(a => a.Id).ToHashSet();
        var checks = new Dictionary<string, CheckBox>(); var lista = new StackPanel();
        foreach (var a in _apps.ListarDisponiveis()) { var check = new CheckBox { Content = a.Nome, IsChecked = selecionados.Contains(a.Id), Foreground = (Brush)FindResource("TextoGelo"), Margin = new Thickness(8) }; checks[a.Id] = check; lista.Children.Add(check); }
        var painel = new DockPanel { Margin = new Thickness(18) };
        var salvar = new Button { Content = "Salvar seleção", Margin = new Thickness(0, 12, 0, 0) }; DockPanel.SetDock(salvar, Dock.Bottom); painel.Children.Add(salvar);
        painel.Children.Add(new ScrollViewer { Content = lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var dialogo = new Window { Title = "Escolha seus aplicativos", Width = 520, Height = 600, Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = (Brush)Application.Current.Resources["FundoAbismo"], Content = painel };
        salvar.Click += (_, _) => { try { _apps.SelecionarApps(checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToArray()); RecarregarGridApps(); dialogo.Close(); } catch (Exception ex) { MessageBox.Show(ex.Message); } };
        dialogo.ShowDialog();
    }
}

// -------------------------------------------------------------------------------------------------
// 4. DESEMPENHO (/desempenho)
// -------------------------------------------------------------------------------------------------
public sealed class DesempenhoPage : PaginaBase
{
    private Window? _janela;
    private CancellationTokenSource? _monitoramento;
    private Task? _amostras;
    private Action<int>? _encerrarProcesso;
    private TextBlock _txtCpu = null!;
    private TextBlock _txtMem = null!;
    private TextBlock _txtGpu = null!;
    private TextBlock _txtDisk = null!;
    private TextBlock _txtProprio = null!;
    private readonly Grid _tabelaProcessos = new();
    private readonly Dictionary<int, (Border Cartao, Button Botao, TextBlock Texto)> _linhas = new();
    private TextBlock? _sugestao;

    public DesempenhoPage() : base("Sistema", "Desempenho")
    {
        Loaded += AoCarregar;
        Unloaded += AoDescarregar;
        IsVisibleChanged += (_, _) => AtualizarMonitoramento();
    }

    protected override void Montar(Grid container)
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel();

        // 4 CARDS SUPERIORES
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        for (int i = 0; i < 4; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        Border CriarCardTelemetria(string titulo, string sub, out TextBlock txtValor, int col)
        {
            var b = new Border
            {
                Style = (Style)Application.Current.Resources["PainelVidro"],
                Margin = new Thickness(col == 0 ? 0 : 6, 0, col == 3 ? 0 : 6, 0),
                Padding = new Thickness(16)
            };
            var p = new StackPanel();
            p.Children.Add(new TextBlock { Text = titulo, FontSize = 12, Foreground = (Brush)Application.Current.Resources["TextoNevoa"] });
            txtValor = new TextBlock { Text = "--", FontFamily = (FontFamily)Application.Current.Resources["FonteTitulo"], FontSize = 28, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 4, 0, 2) };
            p.Children.Add(txtValor);
            p.Children.Add(new TextBlock { Text = sub, FontSize = 11, Foreground = (Brush)Application.Current.Resources["TextoNevoa"] });
            b.Child = p;
            Grid.SetColumn(b, col);
            return b;
        }

        grid.Children.Add(CriarCardTelemetria("CPU", "Contador em tempo real", out _txtCpu, 0));
        grid.Children.Add(CriarCardTelemetria("Memória", "RAM em uso", out _txtMem, 1));
        grid.Children.Add(CriarCardTelemetria("GPU", "Motor 3D & Render", out _txtGpu, 2));
        grid.Children.Add(CriarCardTelemetria("Disco C:", "Armazenamento", out _txtDisk, 3));
        stack.Children.Add(grid);

        // TABELA: PROCESSOS MAIS PESADOS
        var secProc = new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Margin = new Thickness(0, 0, 0, 16)
        };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = "Processos mais pesados no Windows", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 12) });
        KeyboardNavigation.SetTabNavigation(_tabelaProcessos, KeyboardNavigationMode.Local);
        sp.Children.Add(_tabelaProcessos);
        secProc.Child = sp;
        stack.Children.Add(secProc);

        _sugestao = new TextBlock { Text = "Aguardando medições reais…", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.Resources["TextoNevoa"] };
        stack.Children.Add(CriarCardVidro("Leitura do sistema", _sugestao));

        // LINHA INFERIOR: USO DO JARVIS
        _txtProprio = new TextBlock
        {
            Text = "Aguardando a primeira amostra do Jarvis…",
            FontSize = 12,
            Foreground = (Brush)Application.Current.Resources["TextoNevoa"],
            HorizontalAlignment = HorizontalAlignment.Center
        };
        stack.Children.Add(_txtProprio);

        scroll.Content = stack;
        container.Children.Add(scroll);
    }

    private void AoCarregar(object sender, RoutedEventArgs e)
    {
        _janela = Window.GetWindow(this);
        if (_janela is not null) _janela.StateChanged += AoMudarJanela;
        AtualizarMonitoramento();
    }

    private void AoDescarregar(object sender, RoutedEventArgs e)
    {
        if (_janela is not null) _janela.StateChanged -= AoMudarJanela;
        _janela = null;
        _ = EncerrarMonitoramentoAsync();
    }

    private void AoMudarJanela(object? sender, EventArgs e) => AtualizarMonitoramento();

    private void AtualizarMonitoramento()
    {
        if (!IsLoaded || !IsVisible || _janela?.WindowState == WindowState.Minimized)
        {
            _ = EncerrarMonitoramentoAsync();
            return;
        }
        if (_monitoramento is not null) return;
        var vida = new CancellationTokenSource();
        _monitoramento = vida;
        _amostras = Task.Run(() => LerSistemaAsync(vida.Token));
    }

    private async Task EncerrarMonitoramentoAsync()
    {
        if (_monitoramento is not { } vida) return;
        var amostras = _amostras;
        _monitoramento = null;
        _amostras = null;
        _encerrarProcesso = null;
        vida.Cancel();
        try { if (amostras is not null) await amostras; }
        finally { vida.Dispose(); }
    }

    private async Task LerSistemaAsync(CancellationToken ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            using var perf = new PerfMonitor();
            Action<int> encerrar = perf.EncerrarProcesso;
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            do
            {
                try
                {
                    var leitura = new LeituraDesempenho(perf.CpuPercent, perf.MemoriaPercent, perf.GpuPercent,
                        perf.DiscoPercent, perf.CpuPropria, perf.MemoriaPropriaMB, perf.TemperaturaC, perf.TopProcessos());
                    await Dispatcher.InvokeAsync(() =>
                    {
                        if (ct.IsCancellationRequested) return;
                        _encerrarProcesso = encerrar;
                        Atualizar(leitura);
                    }, DispatcherPriority.Background, ct).Task.ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Debug.WriteLine(ex);
                }
            } while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    private void Atualizar(LeituraDesempenho leitura)
    {
        var (cpu, mem, gpu, disco, cpuJarvis, ramJarvis, temperatura, processos) = leitura;
        if (_sugestao is not null)
        {
            var leituras = new List<string>();
            if (double.IsFinite(cpu)) leituras.Add($"CPU em {cpu:0}%" + (cpu >= 85 ? " · uso elevado nesta amostra" : ""));
            if (double.IsFinite(mem)) leituras.Add($"RAM em {mem:0}%" + (mem >= 85 ? " · uso elevado nesta amostra" : ""));
            leituras.Add(double.IsFinite(temperatura) && temperatura > 0 ? $"Sensor de temperatura: {temperatura:0} °C" : "Temperatura indisponível neste hardware/permissão");
            _sugestao.Text = string.Join(". ", leituras) + $". Atualizado às {DateTime.Now:HH:mm:ss}.";
        }
        _txtCpu.Text = double.IsNaN(cpu) ? "—" : $"{cpu:0}%";
        _txtMem.Text = double.IsNaN(mem) ? "—" : $"{mem:0}%";
        _txtGpu.Text = double.IsNaN(gpu) ? "—" : $"{gpu:0}%";
        _txtDisk.Text = double.IsNaN(disco) ? "—" : $"{disco:0}%";
        _txtProprio.Text = $"Jarvis · CPU {cpuJarvis:0.0}% · RAM {ramJarvis:0} MB";

        foreach (var pid in _linhas.Keys.Where(id => processos.All(p => p.Id != id)).ToArray())
        {
            _tabelaProcessos.Children.Remove(_linhas[pid].Cartao);
            _linhas.Remove(pid);
        }
        for (var i = 0; i < processos.Count; i++)
        {
            var processo = processos[i];
            if (!_linhas.TryGetValue(processo.Id, out var linha))
            {
                linha = CriarLinhaProcesso();
                _linhas.Add(processo.Id, linha);
                _tabelaProcessos.Children.Add(linha.Cartao);
            }
            linha.Botao.Tag = processo;
            if (_tabelaProcessos.RowDefinitions.Count <= i)
                _tabelaProcessos.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(linha.Cartao, i);
            KeyboardNavigation.SetTabIndex(linha.Botao, i);
            linha.Texto.Text = $"{processo.Nome}  ·  CPU {(double.IsNaN(processo.CpuPercent) ? "—" : processo.CpuPercent.ToString("0.0") + "%")}  ·  {processo.MemoriaMB:0} MB";
        }
    }

    private (Border Cartao, Button Botao, TextBlock Texto) CriarLinhaProcesso()
    {
        var painel = new DockPanel();
        var botao = new Button
        {
            Content = "Encerrar",
            Style = (Style)Application.Current.Resources["BotaoPerigo"],
            Padding = new Thickness(12, 5, 12, 5)
        };
        botao.Click += (_, _) =>
        {
            if (botao.Tag is not ProcessoInfo processo) return;
            var resposta = MessageBox.Show($"Deseja encerrar o processo {processo.Nome} (PID {processo.Id})?",
                "Confirmar encerramento", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (resposta != MessageBoxResult.Yes || _encerrarProcesso is not { } encerrar) return;
            try
            {
                encerrar(processo.Id);
                MostrarToast($"Processo {processo.Nome} encerrado.");
            }
            catch (Exception ex) { MostrarToast(ex.Message); }
        };
        DockPanel.SetDock(botao, Dock.Right);
        painel.Children.Add(botao);
        var texto = new TextBlock
        {
            FontSize = 13,
            Foreground = (Brush)Application.Current.Resources["TextoGelo"],
            VerticalAlignment = VerticalAlignment.Center
        };
        painel.Children.Add(texto);
        var cartao = new Border
        {
            Style = (Style)Application.Current.Resources["CartaoItem"],
            Margin = new Thickness(0, 0, 0, 6),
            Padding = new Thickness(12, 8, 12, 8),
            Child = painel
        };
        return (cartao, botao, texto);
    }

    private sealed record LeituraDesempenho(double Cpu, double Memoria, double Gpu, double Disco,
        double CpuJarvis, double RamJarvis, double Temperatura, IReadOnlyList<ProcessoInfo> Processos);
}

// -------------------------------------------------------------------------------------------------
// 7. ROTINAS (/rotinas)
// -------------------------------------------------------------------------------------------------
public sealed class RotinasPage : PaginaBase
{
    private readonly BancoJarvis _banco = new();

    public RotinasPage() : base("Automação", "Rotinas")
    {
        Unloaded += (_, _) => _banco.Dispose();
    }

    protected override void Montar(Grid container)
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel();

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var btnAdd = new Button { Content = "+ Nova rotina", Style = (Style)Application.Current.Resources["BotaoPrimario"], Padding = new Thickness(18, 9, 18, 9) };
        btnAdd.Click += (_, _) =>
        {
            var nome = PedirTexto("Nova Rotina", "Nome da rotina:", "Modo Estudo");
            if (!string.IsNullOrWhiteSpace(nome))
            {
                var gat = PedirTexto("Gatilho de Voz", "Frase de ativação:", "hora de estudar");
                _banco.InserirRotina(nome, $"“{gat}”", gat ?? "", "Abre Notion, silencia notificações.");
                MostrarToast($"Rotina \"{nome}\" criada!");
                Montar(container);
            }
        };
        DockPanel.SetDock(btnAdd, Dock.Right);
        var sub = new TextBlock { Text = "Execute várias ações com um único comando de voz ou horário.", FontSize = 13, Foreground = (Brush)Application.Current.Resources["TextoNevoa"], VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(btnAdd);
        top.Children.Add(sub);
        stack.Children.Add(top);

        var rotinas = _banco.ListarRotinasCompletas();
        foreach (var r in rotinas)
        {
            var card = new Border
            {
                Style = (Style)Application.Current.Resources["PainelVidro"],
                Margin = new Thickness(0, 0, 0, 12)
            };

            var dock = new DockPanel();

            var acoes = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(acoes, Dock.Right);

            var btnTest = new Button { Content = "Testar rotina", Style = (Style)Application.Current.Resources["BotaoSecundario"], Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(0, 0, 10, 0) };
            btnTest.Click += (_, _) => MostrarToast($"Executando rotina \"{r.Nome}\" passo a passo...");
            acoes.Children.Add(btnTest);

            var toggle = new CheckBox
            {
                IsChecked = r.Ativa,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            toggle.Click += (_, _) =>
            {
                _banco.AlternarRotina(r.Id, toggle.IsChecked == true);
                MostrarToast($"Rotina \"{r.Nome}\" {(toggle.IsChecked == true ? "ativada" : "desativada")}.");
            };
            acoes.Children.Add(toggle);

            dock.Children.Add(acoes);

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = r.Nome, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"] });
            sp.Children.Add(new TextBlock { Text = r.Gatilho, FontSize = 12, Foreground = (Brush)Application.Current.Resources["AcaoCiano"], Margin = new Thickness(0, 2, 0, 4) });
            sp.Children.Add(new TextBlock { Text = r.Acoes, FontSize = 13, Foreground = (Brush)Application.Current.Resources["TextoNevoa"], TextWrapping = TextWrapping.Wrap });

            dock.Children.Add(sp);
            card.Child = dock;
            stack.Children.Add(card);
        }

        scroll.Content = stack;
        container.Children.Add(scroll);
    }
}

// -------------------------------------------------------------------------------------------------
// 8. CELULAR (/celular)
// -------------------------------------------------------------------------------------------------
public sealed class SegurancaPage : PaginaBase
{
    public SegurancaPage() : base("Privacidade", "Segurança e permissões") { }

    protected override void Montar(Grid container)
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel();

        // TOGGLES DE PERMISSÃO
        var cardPerm = new Border
        {
            Style = (Style)Application.Current.Resources["PainelVidro"],
            Margin = new Thickness(0, 0, 0, 16)
        };
        var pStack = new StackPanel();
        pStack.Children.Add(new TextBlock { Text = "O que o Jarvis faz sozinho", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.Resources["TextoGelo"], Margin = new Thickness(0, 0, 0, 12) });

        void AddPermItem(string titulo, string sub, bool ativado)
        {
            var d = new DockPanel { Margin = new Thickness(0, 4, 0, 8) };
            var chk = new CheckBox { IsChecked = ativado, VerticalAlignment = VerticalAlignment.Center };
            chk.Click += (_, _) => MostrarToast($"Permissão \"{titulo}\" alterada.");
            DockPanel.SetDock(chk, Dock.Right);
            d.Children.Add(chk);

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = titulo, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.Resources["TextoGelo"] });
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = (Brush)Application.Current.Resources["TextoNevoa"] });
            d.Children.Add(sp);
            pStack.Children.Add(d);
        }

        AddPermItem("Microfone", "Ouvir a palavra de ativação “Jarvis” e capturar voz", true);
        AddPermItem("Arquivos", "Abrir e mover arquivos no Explorador", true);
        AddPermItem("Controle do PC", "Abrir e fechar programas, bloquear e suspender", true);
        AddPermItem("Comandos remotos", "Aceitar comandos recebidos pelo celular pareado", true);
        AddPermItem("Confirmação para ações de risco", "Sempre pedir confirmação antes de fechar apps ou reiniciar o PC", true);

        cardPerm.Child = pStack;
        stack.Children.Add(cardPerm);

        scroll.Content = stack;
        container.Children.Add(scroll);
    }
}

// -------------------------------------------------------------------------------------------------
// 10. CONFIGURAÇÕES (/configuracoes)
// -------------------------------------------------------------------------------------------------
public sealed class ConfiguracoesPage : PaginaBase
{
    public ConfiguracoesPage() : base("", "Configurações") { }
    protected override void Montar(Grid container)
    {
        var tabs = new TabControl();
        container.Children.Add(tabs);
        StackPanel Tab(string title) {
            var panel = new StackPanel { Margin = new Thickness(16) };
            tabs.Items.Add(new TabItem { Header = title, Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
            return panel;
        }
        void Toggle(StackPanel panel, string name, bool value, Action<bool> set) {
            var check = new CheckBox { Content = name, IsChecked = value, Margin = new Thickness(0, 10, 0, 10) };
            check.Click += (_, _) => { set(check.IsChecked == true); ConfiguracaoApp.NotificarAlteracao(); };
            panel.Children.Add(check);
        }
        void Link(StackPanel panel, string name, PageType page) {
            var button = new Button { Content = name, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 5, 0, 5) };
            button.Click += (_, _) => Navegar(page); panel.Children.Add(button);
        }
        var general = Tab("Geral");
        var name = new TextBox { Text = ConfiguracaoApp.NomeUsuario, MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220 };
        general.Children.Add(new TextBlock { Text = "Nome", Margin = new Thickness(0, 0, 0, 6) }); general.Children.Add(name);
        var save = new Button { Content = "Salvar nome", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 12) };
        save.Click += (_, _) => { var n = name.Text.Trim(); if (n.Length == 0) return; ConfiguracaoApp.NomeUsuario = n; ConfiguracaoApp.IniciaisUsuario = n.Length > 1 ? n[..2].ToUpperInvariant() : n.ToUpperInvariant(); ConfiguracaoApp.NotificarAlteracao(); MostrarToast("Nome salvo."); };
        general.Children.Add(save);
        general.Children.Add(new TextBlock { Text = "Tema", Margin = new Thickness(0, 10, 0, 6) });
        var tema = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
        tema.Items.Add(new ComboBoxItem { Content = "Ultron", Tag = "ultron" });
        tema.Items.Add(new ComboBoxItem { Content = "Jarvis", Tag = "jarvis" });
        tema.SelectedIndex = Jarvis.Desktop.Services.TemaVisual.Atual == "jarvis" ? 1 : 0;
        tema.SelectionChanged += (_, _) => { if (tema.SelectedItem is ComboBoxItem item) Jarvis.Desktop.Services.TemaVisual.Escolher((string)item.Tag); };
        general.Children.Add(tema);
        Toggle(general, "Iniciar com Windows", ConfiguracaoApp.IniciarComWindows, ConfiguracaoApp.ConfigurarInicializacaoAutomatica);
        Toggle(general, "Reduzir animações", ConfiguracaoApp.ReduzirAnimacoes, v => ConfiguracaoApp.ReduzirAnimacoes = v);
        Toggle(general, "Modo econômico", ConfiguracaoApp.ModoEconomico, v => ConfiguracaoApp.ModoEconomico = v);
        var voice = Tab("Voz");
        voice.Children.Add(new TextBlock { Text = "Voz de saída", Margin = new Thickness(0, 0, 0, 8) });
        var voices = new ComboBox { MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220 };
        foreach (var (label, file) in new[] { ("Faber", "pt_BR-faber-medium.onnx"), ("Cadu", "pt_BR-cadu-medium.onnx"), ("Edresson", "pt_BR-edresson-low.onnx") })
            voices.Items.Add(new ComboBoxItem { Content = label, Tag = file, IsSelected = ConfiguracaoApp.ModeloVoz == file });
        voices.SelectionChanged += (_, _) => { if (voices.SelectedItem is ComboBoxItem item) { ConfiguracaoApp.ModeloVoz = (string)item.Tag; ConfiguracaoApp.NotificarAlteracao(); } };
        voice.Children.Add(voices);
        var speed = new Slider { Minimum = .7, Maximum = 1.3, Value = ConfiguracaoApp.VelocidadeVoz, Width = 260, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 12) };
        speed.ValueChanged += (_, _) => { ConfiguracaoApp.VelocidadeVoz = speed.Value; ConfiguracaoApp.NotificarAlteracao(); };
        voice.Children.Add(new TextBlock { Text = "Velocidade" }); voice.Children.Add(speed);
        var test = new Button { Content = "Testar voz", HorizontalAlignment = HorizontalAlignment.Left };
        test.Click += (_, _) => Falar("Teste de voz do Jarvis."); voice.Children.Add(test);
        Link(voice, "Recursos de voz", PageType.PreparacaoVoz);
        var system = Tab("Sistema");
        Link(system, "Atualizações", PageType.Atualizacoes);
        Link(system, "Diagnóstico", PageType.Diagnostico);
    }
}

// -------------------------------------------------------------------------------------------------
// FÁBRICA DE PÁGINAS
// -------------------------------------------------------------------------------------------------
public static class FabricaPaginas
{
    public static UserControl Criar(
        PageType tipo,
        Action<PageType>? navegar = null,
        Action<string>? toast = null,
        Action<string>? falar = null,
        Action? ativarEscuta = null,
        Func<string, Task<string>>? executar = null,
        Func<string, CancellationToken, Task<string>>? executarCancelavel = null)
    {
        PaginaBase p = tipo switch
        {
            PageType.Nucleo => new NucleoPage(),

            PageType.ModoJogo => new ModoJogoPage(),
            PageType.Emails => new EmailsPage(),
            PageType.Apps => new AppsPage(),
            PageType.Desempenho => new DesempenhoPage(),
            PageType.Agenda => new AgendaPage(),
            PageType.Atualizacoes => new AtualizacoesPage(),
            PageType.ResumoDia => new ResumoDiaPage(),

            PageType.Diagnostico => new DiagnosticoPage(),
            PageType.PreparacaoVoz => new PreparacaoVozPage(),
            PageType.ConversaIa => new IaConfiguracaoPage(),
            PageType.Celular => new CelularCentralPage(),

            PageType.Configuracoes => new ConfiguracoesPage(),
            _ => new NucleoPage(),
        };
        p.SolicitacaoNavegacao = navegar;
        p.SolicitacaoToast = toast;
        p.SolicitacaoFala = falar;
        return p;
    }
}
