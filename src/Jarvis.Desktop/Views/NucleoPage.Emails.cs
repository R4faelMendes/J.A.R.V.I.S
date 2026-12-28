using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Jarvis.Core;

namespace Jarvis.Desktop.Views.Pages;

public sealed partial class NucleoPage
{
    private sealed class VisibilidadeTranscricao : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture) =>
            value is null ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    private sealed class ResumoVisual : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture) =>
            value is CaixaEntrada caixa ? CriarResumo(caixa) : null!;
        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    private static Border CriarResumo(CaixaEntrada caixa)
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
        var topo = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var pt = CultureInfo.GetCultureInfo("pt-BR");
        var contagem = Texto(caixa.NaoLidos.ToString("N0", pt) + (caixa.NaoLidos == 1 ? " não lida" : " não lidas"), "AcaoCiano", true);
        DockPanel.SetDock(contagem, Dock.Right);
        topo.Children.Add(contagem);
        topo.Children.Add(Texto("Caixa de entrada  ·  " + caixa.Total.ToString("N0", pt), "TextoGelo", true));
        corpo.Children.Add(topo);
        foreach (var m in caixa.Mensagens)
        {
            var linha = new Grid { Height = 27, ToolTip = m.Remetente + Environment.NewLine + m.Assunto };
            linha.ColumnDefinitions.Add(new() { Width = new GridLength(16) });
            linha.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
            linha.ColumnDefinitions.Add(new() { Width = new GridLength(2, GridUnitType.Star) });
            linha.ColumnDefinitions.Add(new() { Width = new GridLength(48) });
            void Adicionar(int coluna, TextBlock texto)
            {
                Grid.SetColumn(texto, coluna);
                linha.Children.Add(texto);
            }
            if (m.NaoLido) Adicionar(0, Texto("●", "AcaoCiano"));
            var nome = Texto(ResumoCaixaEntrada.NomeRemetente(m.Remetente), "TextoGelo", m.NaoLido);
            nome.Margin = new Thickness(0, 0, 12, 0);
            Adicionar(1, nome);
            Adicionar(2, Texto(string.IsNullOrWhiteSpace(m.Assunto) ? "Sem assunto" : m.Assunto, "TextoNevoa"));
            var data = m.Data.LocalDateTime;
            var hora = Texto(m.Data == DateTimeOffset.MinValue ? "" : data.ToString(data.Date == DateTime.Today ? "HH:mm" : "dd/MM", pt), "TextoNevoa");
            hora.TextAlignment = TextAlignment.Right;
            Adicionar(3, hora);
            corpo.Children.Add(linha);
        }
        var painel = new Border { Child = corpo, CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 10, 14, 8), BorderThickness = new Thickness(1), Margin = new Thickness(0, 4, 0, 8) };
        painel.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo");
        painel.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
        return painel;
    }
}
