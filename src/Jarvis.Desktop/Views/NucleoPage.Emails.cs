using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Jarvis.Core;

namespace Jarvis.Desktop.Views.Pages;

public sealed partial class NucleoPage
{
    public event Action<string>? AbrirEmail;

    private sealed class VisibilidadeTranscricao : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture) =>
            value is null ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    private sealed class ResumoVisual(Action abrir, Action<string> selecionar) : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture) =>
            value is CaixaEntrada caixa ? CriarResumo(caixa, abrir, selecionar) : null!;
        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    private static Border CriarResumo(CaixaEntrada caixa, Action abrir, Action<string> selecionar)
    {
        static TextBlock Texto(string valor, string cor, bool destaque = false)
        {
            var texto = new TextBlock
            {
                Text = valor.ReplaceLineEndings(" "), FontSize = 13,
                FontWeight = destaque ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            texto.SetResourceReference(TextBlock.ForegroundProperty, cor);
            return texto;
        }

        var corpo = new StackPanel();
        var topo = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
        var todos = new Button { Content = "Ver todos  ›", Padding = new Thickness(10, 4, 10, 4),
            FontSize = 12, ToolTip = "Abrir caixa de entrada" };
        todos.Click += (_, _) => abrir();
        DockPanel.SetDock(todos, Dock.Right);
        topo.Children.Add(todos);
        var titulo = Texto("E-mails recentes", "TextoGelo", true);
        titulo.FontSize = 16;
        titulo.Margin = new Thickness(0, 0, 12, 0);
        topo.Children.Add(titulo);
        var pt = CultureInfo.GetCultureInfo("pt-BR");
        var contagem = Texto(caixa.NaoLidos.ToString("N0", pt) + (caixa.NaoLidos == 1 ? " não lida" : " não lidas"), "AcaoCiano", true);
        contagem.ToolTip = caixa.Total.ToString("N0", pt) + " mensagens na caixa de entrada";
        topo.Children.Add(contagem);
        corpo.Children.Add(topo);

        foreach (var m in caixa.Mensagens.Take(3))
        {
            var nome = ResumoCaixaEntrada.NomeRemetente(m.Remetente);
            var assunto = string.IsNullOrWhiteSpace(m.Assunto) ? "Sem assunto" : m.Assunto;
            var linha = new DockPanel { ToolTip = new TextBlock { Text = m.Remetente + Environment.NewLine + assunto,
                MaxWidth = 420, TextWrapping = TextWrapping.Wrap } };
            var inicial = Texto(StringInfo.GetNextTextElement(nome).ToUpper(pt), m.NaoLido ? "AcaoCiano" : "TextoNevoa", true);
            inicial.HorizontalAlignment = HorizontalAlignment.Center;
            var avatar = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1), Child = inicial, Margin = new Thickness(0, 0, 12, 0) };
            avatar.SetResourceReference(Border.BorderBrushProperty, m.NaoLido ? "AcaoCiano" : "BordaLinha");
            linha.Children.Add(avatar);

            var texto = new StackPanel();
            var meta = new DockPanel();
            var data = m.Data.LocalDateTime;
            var hora = Texto(m.Data == DateTimeOffset.MinValue ? "" : data.ToString(data.Date == DateTime.Today ? "HH:mm" : "dd/MM", pt), "TextoNevoa");
            hora.FontSize = 12;
            hora.Margin = new Thickness(10, 0, 0, 0);
            DockPanel.SetDock(hora, Dock.Right);
            meta.Children.Add(hora);
            meta.Children.Add(Texto(nome, "TextoGelo", m.NaoLido));
            texto.Children.Add(meta);
            var tema = Texto(assunto, m.NaoLido ? "TextoGelo" : "TextoNevoa");
            tema.Margin = new Thickness(0, 2, 0, 0);
            texto.Children.Add(tema);
            linha.Children.Add(texto);
            var separador = new Border { Child = linha, Padding = new Thickness(0, 7, 0, 7),
                BorderThickness = new Thickness(0, corpo.Children.Count == 1 ? 0 : 1, 0, 0) };
            separador.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
            var botao = new Button
            {
                Content = separador, Padding = new Thickness(0), BorderThickness = new Thickness(0),
                Background = System.Windows.Media.Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            System.Windows.Automation.AutomationProperties.SetName(botao, $"Abrir e-mail de {nome}: {assunto}");
            botao.Click += (_, _) => selecionar(m.Id);
            corpo.Children.Add(botao);
        }
        var painel = new Border { Child = corpo, CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 10, 14, 8), BorderThickness = new Thickness(1), Margin = new Thickness(0, 4, 0, 8) };
        painel.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo");
        painel.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
        return painel;
    }
}
