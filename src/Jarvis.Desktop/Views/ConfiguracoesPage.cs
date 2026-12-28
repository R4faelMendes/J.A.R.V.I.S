using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Jarvis.Core;
using Jarvis.Desktop.Services;

namespace Jarvis.Desktop.Views.Pages;

public sealed class ConfiguracoesPage : PaginaBase
{
    public ConfiguracoesPage() : base("", "Configurações") { }

    private static TextBlock Texto(string text, int size = 14, bool muted = false)
    {
        var label = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center };
        label.SetResourceReference(TextBlock.ForegroundProperty, muted ? "TextoNevoa" : "TextoGelo");
        return label;
    }

    private static StackPanel Cartao(Panel parent, string titulo, string simbolo)
    {
        var body = new StackPanel();
        var card = new Border { Child = body, Margin = new Thickness(7), Padding = new Thickness(20,16,20,18) };
        card.SetResourceReference(StyleProperty, "PainelVidro");
        parent.Children.Add(card);
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,0,0,14) };
        var icon = Texto(simbolo, 18);
        icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
        icon.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano");
        icon.Margin = new Thickness(0,0,10,0);
        header.Children.Add(icon);
        var title = Texto(titulo, 18);
        title.FontWeight = FontWeights.SemiBold;
        header.Children.Add(title);
        body.Children.Add(header);
        return body;
    }

    private static void Opcao(Panel panel, string nome, string detalhe, bool valor, Action<bool> alterar)
    {
        var labels = new StackPanel();
        labels.Children.Add(Texto(nome));
        labels.Children.Add(Texto(detalhe, 12, true));
        var check = new CheckBox { Content = labels, IsChecked = valor, Margin = new Thickness(0,6,0,6) };
        System.Windows.Automation.AutomationProperties.SetName(check, nome);
        check.Click += (_, _) => { alterar(check.IsChecked == true); ConfiguracaoApp.NotificarAlteracao(); };
        panel.Children.Add(check);
    }

    protected override void Montar(Grid container)
    {
        var body = new StackPanel { MaxWidth = 1190 };
        container.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var grid = new UniformGrid { Columns = 2 };
        body.Children.Add(grid);
        var perfil = Cartao(grid, "Perfil", "\uE77B");
        perfil.Children.Add(Texto("Como o Jarvis deve chamar você?", 14, true));
        var linha = new DockPanel { Margin = new Thickness(0,12,0,0) };
        perfil.Children.Add(linha);
        var nome = new TextBox { Text = ConfiguracaoApp.NomeUsuario, VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(nome, "Nome");
        var salvar = new Button { Content = "Salvar nome", Margin = new Thickness(10,0,0,0) };
        salvar.SetResourceReference(StyleProperty, "BotaoPrimario");
        DockPanel.SetDock(salvar, Dock.Right);
        linha.Children.Add(salvar);
        linha.Children.Add(nome);
        void Salvar()
        {
            var n = nome.Text.Trim();
            if (n.Length == 0) { MostrarToast("Digite seu nome."); return; }
            ConfiguracaoApp.NomeUsuario = n;
            ConfiguracaoApp.IniciaisUsuario = n[..Math.Min(n.Length, 2)].ToUpperInvariant();
            ConfiguracaoApp.NotificarAlteracao();
            MostrarToast("Nome salvo.");
        }
        salvar.Click += (_, _) => Salvar();
        nome.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Salvar(); };
        Opcao(perfil, "Iniciar com o Windows", "Abrir o Jarvis ao entrar na conta.", ConfiguracaoApp.IniciarComWindows, ConfiguracaoApp.ConfigurarInicializacaoAutomatica);

        var design = Cartao(grid, "Aparência", "\uE790");
        design.Children.Add(Texto("O celular pareado acompanha o tema do PC.", 14, true));
        var temas = new UniformGrid { Columns = 2, Margin = new Thickness(-4,12,-4,0) };
        design.Children.Add(temas);
        void Selecionar()
        {
            foreach (Button b in temas.Children)
            {
                var ativo = (string)b.Tag == TemaVisual.Atual;
                b.SetResourceReference(BorderBrushProperty, ativo ? "AcaoCiano" : "BordaLinha");
                b.BorderThickness = new Thickness(ativo ? 2 : 1);
                b.ToolTip = ativo ? "Tema atual" : "Usar este tema";
            }
        }
        foreach (var id in new[] { "jarvis", "ultron" })
        {
            var label = id == "jarvis" ? "Jarvis" : "Ultron";
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(new Image { Width = 36, Height = 36, Margin = new Thickness(0,0,10,0),
                Source = new System.Windows.Media.Imaging.BitmapImage(new Uri($"pack://application:,,,/Jarvis.Desktop;component/Assets/Artwork/orbita_{id}.png")) });
            content.Children.Add(Texto(label, 15));
            var theme = new Button { Content = content, Tag = id, Height = 68, Margin = new Thickness(4,0,4,0) };
            System.Windows.Automation.AutomationProperties.SetName(theme, label);
            theme.Click += (_, _) => { TemaVisual.Escolher(id); Selecionar(); };
            temas.Children.Add(theme);
        }
        Selecionar();

        var voz = Cartao(grid, "Voz do Jarvis", "\uE720");
        var lista = new ComboBox();
        System.Windows.Automation.AutomationProperties.SetName(lista, "Voz de saída");
        foreach (var (titulo, arquivo) in new[] { ("Faber", "pt_BR-faber-medium.onnx"), ("Cadu", "pt_BR-cadu-medium.onnx"), ("Edresson", "pt_BR-edresson-low.onnx") })
            lista.Items.Add(new ComboBoxItem { Content = titulo, Tag = arquivo, IsSelected = ConfiguracaoApp.ModeloVoz == arquivo });
        var avisoVoz = Texto("", 12, true);
        void ConferirVoz()
        {
            var recurso = ServicosAplicacao.PreparacaoVoz.Verificar().FirstOrDefault(r => r.Nome == "Voz em português");
            var atual = lista.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag as string == recurso?.Detalhe);
            avisoVoz.Text = recurso?.Pronto != true ? "Instale uma voz em Recursos de voz." :
                recurso.Detalhe != ConfiguracaoApp.ModeloVoz ? $"Usando {atual?.Content ?? recurso.Detalhe} até instalar a voz selecionada." : "";
            avisoVoz.Visibility = avisoVoz.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        ConferirVoz();
        lista.SelectionChanged += (_, _) => { if (lista.SelectedItem is ComboBoxItem item) { ConfiguracaoApp.ModeloVoz = (string)item.Tag; ConfiguracaoApp.NotificarAlteracao(); ConferirVoz(); } };
        voz.Children.Add(lista);
        voz.Children.Add(avisoVoz);
        var ritmo = new DockPanel { Margin = new Thickness(0,10,0,10) };
        var speed = new Slider { Minimum = .7, Maximum = 1.3, Value = ConfiguracaoApp.VelocidadeVoz, TickFrequency = .05, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(speed, "Velocidade");
        var valor = Texto($"Velocidade   {speed.Value:0.00}×", 13, true);
        valor.Width = 136;
        ritmo.Children.Add(valor);
        ritmo.Children.Add(speed);
        voz.Children.Add(ritmo);
        speed.ValueChanged += (_, _) => { valor.Text = $"Velocidade   {speed.Value:0.00}×"; ConfiguracaoApp.VelocidadeVoz = speed.Value; ConfiguracaoApp.NotificarAlteracao(); };
        var acoes = new UniformGrid { Columns = 2 };
        voz.Children.Add(acoes);
        var testar = new Button { Content = "Testar voz", Margin = new Thickness(0,0,5,0) };
        testar.Click += (_, _) => Falar("Olá! Esta é a minha voz.");
        acoes.Children.Add(testar);
        void Link(Panel painel, string texto, PageType pagina)
        {
            var botao = new Button { Content = texto, Margin = new Thickness(5,0,5,0) };
            botao.Click += (_, _) => Navegar(pagina);
            painel.Children.Add(botao);
        }
        Link(acoes, "Recursos de voz", PageType.PreparacaoVoz);
        var sistema = Cartao(grid, "Desempenho", "\uE9D9");
        Opcao(sistema, "Reduzir animações", "Limita o movimento da interface.", ConfiguracaoApp.ReduzirAnimacoes, v => ConfiguracaoApp.ReduzirAnimacoes = v);
        Opcao(sistema, "Modo econômico", "Reduz a atividade do reator em repouso.", ConfiguracaoApp.ModoEconomico, v => ConfiguracaoApp.ModoEconomico = v);
        var ferramentas = new UniformGrid { Columns = 2, Margin = new Thickness(2,8,2,8) };
        Link(ferramentas, "Diagnóstico", PageType.Diagnostico);
        Link(ferramentas, "Atualizações", PageType.Atualizacoes);
        body.Children.Add(ferramentas);
    }
}
