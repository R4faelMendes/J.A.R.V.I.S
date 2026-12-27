using System.Windows;
using System.Windows.Controls;
using Jarvis.Core;
using Jarvis.Desktop.Services;

namespace Jarvis.Desktop.Views.Pages;

public sealed class PreparacaoVozPage : PaginaBase
{
    private readonly CancellationTokenSource _vida = new();
    private CancellationTokenSource? _operacao;
    public PreparacaoVozPage() : base("PRIMEIROS PASSOS", "Recursos de voz")
    {
        Unloaded += (_, _) => { _operacao?.Cancel(); _vida.Cancel(); };
    }
    protected override void Montar(Grid container)
    {
        var servico = ServicosAplicacao.PreparacaoVoz;
        var stack = new StackPanel();
        var config = new Button { Content = "Voltar às configurações", HorizontalAlignment = HorizontalAlignment.Left };
        config.Click += (_, _) => Navegar(PageType.Configuracoes); stack.Children.Add(config);
        var lista = new StackPanel { Margin = new Thickness(0, 16, 0, 12) }; stack.Children.Add(lista);
        void Atualizar() {
            lista.Children.Clear();
            foreach (var recurso in servico.Verificar()) lista.Children.Add(CriarCardVidro((recurso.Pronto ? "Pronto · " : "Pendente · ") + recurso.Nome, DiagnosticoPage.Label(recurso.Detalhe)));
        }
        Atualizar();
        stack.Children.Add(DiagnosticoPage.Label("Pasta de instalação: " + servico.Pasta));
        var status = DiagnosticoPage.Label("Instale os recursos pendentes ou repare os arquivos danificados.");
        var barra = new ProgressBar { Height = 6, Margin = new Thickness(0, 10, 0, 12) };
        var instalar = new Button { Content = "Instalar ou reparar", Style = (Style)FindResource("BotaoPrimario"), Margin = new Thickness(0, 0, 8, 8) };
        var testar = new Button { Content = "Testar voz", Margin = new Thickness(0, 0, 8, 8) };
        var mic = new Button { Content = "Testar microfone por 5 segundos", Margin = new Thickness(0, 0, 8, 8) };
        var cancelar = new Button { Content = "Cancelar", IsEnabled = false, Margin = new Thickness(0, 0, 0, 8) };
        var botoes = new WrapPanel(); foreach (var b in new[] { instalar, testar, mic, cancelar }) botoes.Children.Add(b);
        async Task Executar(Func<CancellationToken, Task<string>> acao) {
            if (_operacao is not null) return;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(_vida.Token); _operacao = cts;
            instalar.IsEnabled = testar.IsEnabled = mic.IsEnabled = false; cancelar.IsEnabled = true; barra.IsIndeterminate = true;
            try { status.Text = await acao(cts.Token); }
            catch (OperationCanceledException) { status.Text = "Operação cancelada. Os arquivos já instalados foram mantidos."; }
            catch (Exception ex) { status.Text = "Não foi possível concluir: " + ex.Message; }
            finally { _operacao = null; instalar.IsEnabled = testar.IsEnabled = mic.IsEnabled = true; cancelar.IsEnabled = false; barra.IsIndeterminate = false; Atualizar(); }
        }
        instalar.Click += async (_, _) => await Executar(async ct => {
            await servico.InstalarAsync(new Progress<ProgressoDownload>(p => { if (_operacao?.Token == ct) status.Text = p.Etapa + (p.Bytes > 0 ? $" · {p.Bytes / 1048576d:0.0} MB" : ""); }), ct);
            return "Recursos verificados. Se o microfone já estava em uso, reinicie o Jarvis antes de testar a voz.";
        });
        testar.Click += async (_, _) => await Executar(servico.TestarAsync);
        mic.Click += async (_, _) => { status.Text = "Fale por 5 segundos. O áudio fica neste computador. O teste não executa comandos."; await Executar(servico.TestarMicrofoneAsync); };
        cancelar.Click += (_, _) => _operacao?.Cancel();
        stack.Children.Add(status); stack.Children.Add(barra); stack.Children.Add(botoes);
        container.Children.Add(new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
