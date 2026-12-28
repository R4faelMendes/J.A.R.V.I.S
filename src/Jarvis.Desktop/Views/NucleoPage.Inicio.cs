using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Jarvis.Core;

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
}
