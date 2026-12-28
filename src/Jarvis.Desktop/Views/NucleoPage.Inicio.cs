using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Jarvis.Core;
using Jarvis.Desktop.Services;

namespace Jarvis.Desktop.Views.Pages;

public sealed partial class NucleoPage
{
    private void MontarInicio(Grid container, StackPanel detalhes)
    {
        var inicio = new Grid { MaxWidth = 1040, MaxHeight = 960 };
        inicio.RowDefinitions.Add(new());
        inicio.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var orb = new AudioOrbView();
        orb.SetBinding(AudioOrbView.EstadoProperty, new Binding("EstadoReator"));
        orb.SetBinding(AudioOrbView.NivelAudioProperty, new Binding("NivelAudio"));
        inicio.Children.Add(orb);

        var centro = new StackPanel { MaxWidth = 680 };
        Grid.SetRow(centro, 1);
        inicio.Children.Add(centro);
        var resposta = T("", 17);
        resposta.TextAlignment = TextAlignment.Center;
        resposta.SetBinding(TextBlock.TextProperty, new Binding("UltimaTranscricao"));
        centro.Children.Add(new ScrollViewer
        {
            Content = resposta, MaxHeight = 96, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        centro.Children.Add(Semana());
        container.ColumnDefinitions.Add(new());
        container.ColumnDefinitions.Add(new());
        container.Children.Add(inicio);
        var scroll = new ScrollViewer
        {
            Content = detalhes, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(scroll, 1);
        container.Children.Add(scroll);
    }
    private Border Semana()
    {
        var painel = new StackPanel();
        var dias = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7 };
        var cultura = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var data = DateTime.Today;
        var abrir = Go("Calendário  ·  " + data.ToString("MMMM yyyy", cultura), PageType.Calendario);
        abrir.Margin = new Thickness(0, 0, 0, 6);
        abrir.Padding = new Thickness(6, 3, 6, 3);
        abrir.BorderThickness = new Thickness(0);
        painel.Children.Add(abrir);
        var compromissos = ServicosAplicacao.Agenda.Listar().Where(c => !c.Excluido).ToArray();
        for (int i = 0; i < 7; i++)
        {
            var dia = data.AddDays(i);
            var total = compromissos.Count(c => c.Inicio.LocalDateTime.Date <= dia && c.Fim.LocalDateTime.Date >= dia);
            var nome = dia.ToString("dddd, dd 'de' MMMM", cultura);
            var rotulo = new StackPanel();
            rotulo.Children.Add(new TextBlock { Text = dia.ToString("ddd", cultura).TrimEnd('.').ToUpper(cultura),
                FontSize = 10, TextAlignment = TextAlignment.Center });
            rotulo.Children.Add(new TextBlock { Text = dia.ToString("dd"), FontSize = 16,
                FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center });
            var ponto = new System.Windows.Shapes.Ellipse { Width = 5, Height = 5, Margin = new Thickness(0,3,0,0),
                Visibility = total > 0 ? Visibility.Visible : Visibility.Hidden };
            ponto.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, i == 0 ? "SobreAcento" : "AcaoCiano");
            rotulo.Children.Add(ponto);
            var botao = new Button { Content = rotulo, Margin = new Thickness(2, 0, 2, 0),
                ToolTip = nome + " · " + total + (total == 1 ? " compromisso" : " compromissos"), Padding = new Thickness(0,6,0,6) };
            if (i == 0) botao.SetResourceReference(StyleProperty, "BotaoPrimario");
            System.Windows.Automation.AutomationProperties.SetName(botao, (string)botao.ToolTip);
            botao.Click += (_, _) =>
            {
                var janela = Window.GetWindow(this) as MainWindow;
                Navegar(PageType.Calendario);
                if (janela?.AreaConteudo.Content is AgendaPage agenda) agenda.AbrirDia(dia);
            };
            dias.Children.Add(botao);
        }
        painel.Children.Add(dias);
        var cartao = Card(painel);
        cartao.Margin = new Thickness(12, 8, 12, 4);
        return cartao;
    }
}
