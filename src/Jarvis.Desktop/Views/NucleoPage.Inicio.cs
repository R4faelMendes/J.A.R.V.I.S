using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Jarvis.Core;

namespace Jarvis.Desktop.Views.Pages;

public sealed partial class NucleoPage
{
    private void MontarInicio(Grid container, Grid detalhes)
    {
        var inicio = new Grid { MaxWidth = 1040, MaxHeight = 960, MinHeight = 485 };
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
            _detalhesAbertos = abrir;
            AtualizarVisibilidade();
            detalhes.Visibility = abrir ? Visibility.Visible : Visibility.Collapsed;
            painel.Content = abrir ? "Sistema, dispositivos e mídia  ⌃" : "Sistema, dispositivos e mídia  ⌄";
            if (abrir) Dispatcher.InvokeAsync(() => scroll.ScrollToVerticalOffset(inicio.ActualHeight), System.Windows.Threading.DispatcherPriority.Loaded);
            else scroll.ScrollToTop();
        };
        container.Children.Add(scroll);
    }
}
