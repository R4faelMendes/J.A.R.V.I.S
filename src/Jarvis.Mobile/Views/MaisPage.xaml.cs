namespace Jarvis.Mobile.Views;

public partial class MaisPage : ContentPage
{
    public MaisPage()
    {
        InitializeComponent();
        Versao.Text = $"Jarvis {AppInfo.VersionString} · O tema acompanha o PC pareado.";
    }
    private CancellationTokenSource? _atualizacao;

    protected override void OnDisappearing()
    {
        _atualizacao?.Cancel();
        base.OnDisappearing();
    }

    private async void VerificarVersao(object? sender, EventArgs e)
    {
#if ANDROID
        if (_atualizacao is not null) return;
        using var busca = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        _atualizacao = busca;
        BuscarVersao.IsEnabled = false;
        EstadoVersao.IsVisible = true;
        EstadoVersao.Text = "Consultando o PC…";
        try
        {
            var pacote = await App.Conexao.ProcurarAtualizacaoAsync(busca.Token);
            busca.Token.ThrowIfCancellationRequested();
            if (pacote is null)
            {
                EstadoVersao.Text = $"Jarvis {AppInfo.VersionString} está atualizado.";
                return;
            }
            EstadoVersao.Text = $"Versão {pacote.Versao} disponível.";
            if (!await DisplayAlert("Atualizar o Jarvis?", $"Baixar a versão {pacote.Versao} do PC pareado ({pacote.Bytes / 1048576d:N1} MB)? O Android pedirá sua confirmação para instalar.", "Baixar", "Agora não")) return;
            EstadoVersao.Text = "Baixando e verificando o instalador…";
            var caminho = await Task.Run(() => App.Conexao.BaixarAtualizacaoAsync(pacote, busca.Token), busca.Token);
            busca.Token.ThrowIfCancellationRequested();
            var apk = new ReadOnlyFile(caminho, "application/vnd.android.package-archive");
            EstadoVersao.Text = "Confirme a atualização no instalador do Android.";
            if (!await Launcher.Default.OpenAsync(new OpenFileRequest("Atualizar Jarvis", apk)))
                EstadoVersao.Text = "O Android não conseguiu abrir o instalador.";
        }
        catch (OperationCanceledException) { EstadoVersao.Text = "A verificação foi interrompida. Tente novamente."; }
        catch (InvalidDataException) { EstadoVersao.Text = "O instalador não corresponde à atualização. Confira o APK no PC."; }
        catch (InvalidOperationException ex) { EstadoVersao.Text = ex.Message; }
        catch (Exception) { EstadoVersao.Text = "Não foi possível atualizar. Confira a conexão com o PC e tente novamente."; }
        finally
        {
            BuscarVersao.IsEnabled = true;
            _atualizacao = null;
        }
#endif
    }

    private async void AdicionarWidget(object? s, EventArgs e)
    {
#if ANDROID
        if (JarvisWidget.SolicitarFixacao()) return;
#endif
        await DisplayAlert("Widget Jarvis", "Na tela inicial do celular, mantenha um espaço vazio pressionado, abra Widgets e escolha Jarvis · Agenda.", "OK");
    }
    private async void Ir(object? s, EventArgs e)
    {
        var destino = (s as Button)?.ClassId ?? "";
        if (destino == "falar") await Shell.Current.GoToAsync("falar");
        else if (destino == "parear") await Shell.Current.GoToAsync("parear");
        else if (destino is "janelas" or "tela" or "agenda" or "agenda?modo=calendario" or "painel-atalhos") await Shell.Current.GoToAsync(destino);
        else if (destino == "vpn") await Shell.Current.GoToAsync("rede-privada");
        else if (destino == "avancado") await Navigation.PushAsync(new AvancadasPage());
        else if (destino == "aparelho") await Shell.Current.GoToAsync("aparelho");
    }
}
