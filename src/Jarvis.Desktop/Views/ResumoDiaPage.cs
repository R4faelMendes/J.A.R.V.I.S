using System.Windows;
using System.Windows.Controls;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;

public sealed class ResumoDiaPage : PaginaBase
{
    private readonly CancellationTokenSource _vida = new();
    public ResumoDiaPage() : base("HOJE", "Resumo do dia") { Unloaded += (_, _) => _vida.Cancel(); }
    protected override void Montar(Grid container)
    {
        var stack = new StackPanel();
        var atualizar = new Button { Content = "Gerar resumo", Style = (Style)FindResource("BotaoPrimario"), Margin = new Thickness(0, 0, 10, 10) };
        var ouvir = new Button { Content = "Ouvir resumo", IsEnabled = false, Margin = new Thickness(0, 0, 0, 10) };
        var texto = DiagnosticoPage.Label("Gere o resumo para consultar os destaques do dia.");
        atualizar.Click += async (_, _) =>
        {
            atualizar.IsEnabled = ouvir.IsEnabled = false;
            texto.Text = "Consultando suas fontes…";
            try
            {
                var resumo = await ServicosAplicacao.ResumoDia.GerarAsync(_vida.Token);
                _vida.Token.ThrowIfCancellationRequested();
                ouvir.IsEnabled = !string.IsNullOrWhiteSpace(resumo);
                texto.Text = ouvir.IsEnabled ? resumo : "Não há informações para resumir hoje.";
                atualizar.Content = "Atualizar resumo";
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { texto.Text = ex.Message; }
            finally { atualizar.IsEnabled = true; }
        };
        ouvir.Click += (_, _) => Falar(texto.Text);
        stack.Children.Add(new WrapPanel { Children = { atualizar, ouvir } });
        stack.Children.Add(texto);
        container.Children.Add(new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
