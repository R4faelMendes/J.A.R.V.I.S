using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;
using Jarvis.Core;

namespace Jarvis.Desktop.Views.Pages;

public sealed partial class NucleoPage
{
    public Func<string, CancellationToken, Task<string>>? Executar { get; set; }

    private void MontarInicio(Grid container, Grid detalhes)
    {
        var inicio = new Grid { MaxWidth = 1040, MinHeight = 485 };
        inicio.RowDefinitions.Add(new());
        inicio.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var orb = new AudioOrbView { Margin = new Thickness(0, -40, 0, -40) };
        orb.SetBinding(AudioOrbView.EstadoProperty, new Binding("EstadoReator"));
        orb.SetBinding(AudioOrbView.NivelAudioProperty, new Binding("NivelAudio"));
        inicio.Children.Add(orb);

        var centro = new StackPanel { MaxWidth = 680 };
        Grid.SetRow(centro, 1);
        inicio.Children.Add(centro);
        var saudacao = DateTime.Now.Hour switch { < 6 => "Boa noite", < 12 => "Bom dia", < 18 => "Boa tarde", _ => "Boa noite" };
        var titulo = T($"{saudacao}, {ConfiguracaoApp.NomeUsuario}.", 42, Theme.Gelo);
        titulo.TextAlignment = TextAlignment.Center;
        titulo.FontWeight = FontWeights.Medium;
        titulo.TextWrapping = TextWrapping.NoWrap;
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        centro.Children.Add(titulo);

        var resposta = T("", 18);
        resposta.MinHeight = 0;
        resposta.TextAlignment = TextAlignment.Center;
        var dica = T("Como posso ajudar hoje?", 19);
        dica.TextAlignment = TextAlignment.Center;
        resposta.TargetUpdated += (_, _) =>
        {
            bool vazio = string.IsNullOrWhiteSpace(resposta.Text);
            dica.Visibility = vazio ? Visibility.Visible : Visibility.Collapsed;
            resposta.Visibility = vazio ? Visibility.Collapsed : Visibility.Visible;
        };
        resposta.SetBinding(TextBlock.TextProperty, new Binding("UltimaTranscricao") { NotifyOnTargetUpdated = true });
        centro.Children.Add(dica);
        centro.Children.Add(new ScrollViewer { Content = resposta, MaxHeight = 100,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });

        var linha = new DockPanel();
        var campo = new Border { Child = linha, CornerRadius = new CornerRadius(36), Padding = new Thickness(22, 9, 10, 9),
            Margin = new Thickness(0, 28, 0, 20), BorderThickness = new Thickness(1) };
        campo.SetResourceReference(Border.BackgroundProperty, "PainelVidroFundo");
        campo.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
        centro.Children.Add(campo);
        var ondas = new System.Windows.Shapes.Path { Data = Geometry.Parse("M1 10V14 M6 6V18 M11 1V23 M16 7V17 M21 5V19 M26 10V14"),
            StrokeThickness = 2, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,16,0) };
        ondas.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "AcaoCiano");
        linha.Children.Add(ondas);
        var glifo = new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 22 };
        glifo.SetResourceReference(TextBlock.ForegroundProperty, "FundoAbismo");
        var acao = new Button { Width = 48, Height = 48, Content = glifo, Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center, BorderThickness = new Thickness(0),
            Style = (Style)FindResource("BotaoCircular") };
        acao.SetResourceReference(BackgroundProperty, "AcaoCiano");
        DockPanel.SetDock(acao, Dock.Right);
        linha.Children.Add(acao);
        var editor = new Grid();
        linha.Children.Add(editor);
        var entrada = new TextBox { MaxLength = 4000, FontSize = 17, Background = Brushes.Transparent,
            Padding = new Thickness(0), BorderThickness = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(entrada, "Comando ou pergunta");
        editor.Children.Add(entrada);
        var placeholder = T("Digite ou fale com o Jarvis…", 17);
        placeholder.IsHitTestVisible = false;
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        editor.Children.Add(placeholder);

        CancellationTokenSource? espera = null;
        void Atualizar()
        {
            bool vazio = string.IsNullOrWhiteSpace(entrada.Text);
            placeholder.Visibility = entrada.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            glifo.Text = espera != null ? "\uE711" : vazio ? "\uE720" : "\uE74A";
            var nome = espera != null ? "Cancelar espera" : vazio ? "Ativar escuta local (silencie pela bandeja)" : "Enviar comando";
            acao.ToolTip = nome;
            AutomationProperties.SetName(acao, nome);
        }
        async Task Enviar()
        {
            if (espera != null) { espera.Cancel(); return; }
            if (string.IsNullOrWhiteSpace(entrada.Text)) { AtivarEscutaCallback?.Invoke(); return; }
            if (Executar == null) return;
            using var vida = new CancellationTokenSource();
            espera = vida;
            entrada.IsReadOnly = true;
            Atualizar();
            try
            {
                var texto = await Executar(entrada.Text.Trim(), vida.Token);
                if (!vida.IsCancellationRequested) entrada.Clear();
                if (IsLoaded && string.IsNullOrEmpty(texto)) MostrarToast("Sem resposta.");
            }
            catch (OperationCanceledException) { MostrarToast("Espera cancelada."); }
            catch (Exception ex) { MostrarToast(ex.Message); }
            finally { espera = null; entrada.IsReadOnly = false; Atualizar(); }
        }
        entrada.TextChanged += (_, _) => Atualizar();
        entrada.PreviewKeyDown += async (_, e) => {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            if (espera == null && !string.IsNullOrWhiteSpace(entrada.Text)) await Enviar();
        };
        acao.Click += async (_, _) => await Enviar();
        Unloaded += (_, _) => espera?.Cancel();
        Atualizar();

        var atalhos = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (icone, texto, destino) in new[] { ("calendar-days", "Minha agenda", PageType.Agenda),
            ("mail", "E-mails", PageType.Emails), ("sun", "Resumo do dia", PageType.ResumoDia) })
        {
            var botao = Go(texto, destino);
            botao.Margin = new Thickness(6, 0, 6, 0);
            botao.Padding = new Thickness(17, 10, 17, 10);
            var item = new StackPanel { Orientation = Orientation.Horizontal };
            item.Children.Add(Icones.Criar(icone, 16));
            var nome = T(texto, 14, Theme.Gelo);
            nome.Margin = new Thickness(10,0,0,0);
            item.Children.Add(nome);
            botao.Content = item;
            AutomationProperties.SetName(botao, texto);
            atalhos.Children.Add(botao);
        }
        centro.Children.Add(atalhos);
        var painel = new Button
        {
            Content = "Sistema, dispositivos e mídia  ⌄", HorizontalAlignment = HorizontalAlignment.Center,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            Margin = new Thickness(0, 12, 0, 0)
        };
        painel.SetResourceReference(ForegroundProperty, "TextoNevoa");
        detalhes.Visibility = Visibility.Collapsed;
        var pilha = new StackPanel { MaxWidth = 1050 };
        pilha.Children.Add(inicio);
        pilha.Children.Add(painel);
        pilha.Children.Add(detalhes);
        var scroll = new ScrollViewer { Content = pilha, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        container.Margin = new Thickness(0,0,96,0);
        container.SizeChanged += (_, e) => inicio.Height = Math.Max(485, e.NewSize.Height - 58);
        painel.Click += (_, _) =>
        {
            var abrir = detalhes.Visibility != Visibility.Visible;
            detalhes.Visibility = abrir ? Visibility.Visible : Visibility.Collapsed;
            painel.Content = abrir ? "Sistema, dispositivos e mídia  ⌃" : "Sistema, dispositivos e mídia  ⌄";
            if (abrir) Dispatcher.InvokeAsync(() => scroll.ScrollToBottom(), System.Windows.Threading.DispatcherPriority.Loaded);
            else scroll.ScrollToTop();
        };
        container.Children.Add(scroll);
    }
}
