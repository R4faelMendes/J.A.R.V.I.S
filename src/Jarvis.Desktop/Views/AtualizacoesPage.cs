using System.Windows;
using System.Windows.Controls;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;

public sealed class AtualizacoesPage : PaginaBase
{
    private CancellationTokenSource? _operacao;
    public AtualizacoesPage() : base("DISTRIBUIÇÃO", "Atualizações do Jarvis") { Unloaded += (_, _) => _operacao?.Cancel(); }
    protected override void Montar(Grid container)
    {
        var servico = ServicosAplicacao.Atualizador; var stack = new StackPanel();
        stack.Children.Add(DiagnosticoPage.Label("Versão instalada: " + servico.VersaoAtual));
        var status = DiagnosticoPage.Label("Consulte se há uma nova versão do Jarvis.");
        var check = new Button { Content = "Verificar atualizações", Style = (Style)FindResource("BotaoPrimario"), HorizontalAlignment = HorizontalAlignment.Left };
        var download = new Button { Content = "Baixar atualização", IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Left };
        var instalar = new Button { Content = "Instalar e reiniciar", IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Left };
        var cancelar = new Button { Content = "Cancelar download", IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Left };
        VersaoDisponivel? versao = null; string? arquivo = null;
        check.Click += async (_, _) => {
            status.Text = "Procurando atualizações…"; check.IsEnabled = false; download.IsEnabled = false; instalar.IsEnabled = false; arquivo = null; _operacao = new();
            try { versao = await servico.ConsultarAsync(_operacao.Token); status.Text = versao is null ? "Você está na versão mais recente." : "Disponível: " + versao.Versao + "\n\n" + versao.Notas; download.IsEnabled = versao is not null; }
            catch (OperationCanceledException) { } catch (Exception ex) { status.Text = "Não foi possível verificar: " + ex.Message; }
            finally { _operacao.Dispose(); _operacao = null; check.IsEnabled = true; }
        };
        download.Click += async (_, _) => {
            if (versao is null || _operacao is not null) return; arquivo = null; instalar.IsEnabled = false; _operacao = new(); check.IsEnabled = false; download.IsEnabled = false; cancelar.IsEnabled = true;
            var atual = _operacao;
            try { arquivo = await servico.BaixarAsync(versao, new Progress<ProgressoDownload>(p => { if (atual == _operacao) status.Text = $"{p.Etapa}: {p.Bytes / 1048576d:0.0} MB" + (p.Total is { } total ? $" / {total / 1048576d:0.0} MB" : ""); }), _operacao.Token); status.Text = "Atualização pronta para instalar."; instalar.IsEnabled = true; }
            catch (OperationCanceledException) { status.Text = "Download cancelado."; } catch (Exception ex) { status.Text = ex.Message; }
            finally { _operacao.Dispose(); _operacao = null; check.IsEnabled = true; download.IsEnabled = arquivo is null; cancelar.IsEnabled = false; }
        };
        cancelar.Click += (_, _) => _operacao?.Cancel();
        instalar.Click += async (_, _) => {
            if (arquivo is null || MessageBox.Show("O Jarvis será fechado para substituir o executável e abrir a nova versão. Reiniciar agora?", "Atualizar Jarvis", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            check.IsEnabled = instalar.IsEnabled = false;
            try { await servico.InstalarAoSairAsync(arquivo, CancellationToken.None); Application.Current.Shutdown(); }
            catch (Exception ex) { status.Text = "Instalação não iniciada: " + ex.Message; check.IsEnabled = instalar.IsEnabled = true; }
        };
        var acoes = new WrapPanel { Margin = new Thickness(0, 12, 0, 4) };
        foreach (var item in new[] { check, download, cancelar, instalar })
        {
            item.Margin = new Thickness(0, 0, 10, 10);
            acoes.Children.Add(item);
        }
        stack.Children.Add(acoes);
        stack.Children.Add(status);
        container.Children.Add(new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
