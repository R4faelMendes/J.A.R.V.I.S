namespace Jarvis.Mobile.Views;

public partial class FalarPage : ContentPage
{
    private CancellationTokenSource? _gravacao;
    private CancellationTokenSource? _pagina;
    private bool _ocupado;
    public FalarPage() => InitializeComponent();
    protected override void OnAppearing() { base.OnAppearing(); _pagina = new(); Reator.Animar(true); }
    protected override void OnDisappearing() { _pagina?.Cancel(); _gravacao?.Cancel(); Reator.Animar(false); base.OnDisappearing(); }
    private async void Falar(object? s, EventArgs e)
    {
        if (_gravacao is not null) { _gravacao.Cancel(); return; }
        if (_ocupado || _pagina is null) return;
        var visita = _pagina.Token;
        _ocupado = true;
        BotaoFalar.IsEnabled = false;
        string? texto;
        try
        {
#if ANDROID
            if (!App.Conexao.Conectado) { await App.Conexao.VerificarAutomaticamenteAsync(); if (!App.Conexao.Conectado) throw new InvalidOperationException("Conecte o celular ao PC para usar o controle por voz."); }
            visita.ThrowIfCancellationRequested();
            BotaoFalar.IsEnabled = true;
            _gravacao = new(); Reator.Ouvir(true); BotaoFalar.Text = "Terminar gravação"; Transcricao.Text = "Pode falar. A gravação termina quando você fizer uma pausa.";
            var pcm = await Services.MicrofoneJarvis.GravarAsync(n => MainThread.BeginInvokeOnMainThread(() => Reator.Nivel = n), _gravacao.Token); Reator.Ouvir(false);
            _gravacao.Dispose(); _gravacao = null; BotaoFalar.IsEnabled = false; Transcricao.Text = "Transcrevendo o áudio no PC…";
            visita.ThrowIfCancellationRequested();
            texto = await App.Conexao.TranscreverAudioAsync(pcm, visita);
#else
            throw new PlatformNotSupportedException("Use o microfone no aplicativo Android ou os controles do painel.");
#endif
            if (!visita.IsCancellationRequested) await ExecutarAsync(texto, visita);
        }
        catch (OperationCanceledException) { Transcricao.Text = "Gravação encerrada."; }
        catch (Exception ex) { Transcricao.Text = ex.Message; }
        finally { _ocupado = false; Reator.Ouvir(false); _gravacao?.Dispose(); _gravacao = null; BotaoFalar.Text = "Falar com o Jarvis"; BotaoFalar.IsEnabled = true; }
    }
    private async Task ExecutarAsync(string? texto, CancellationToken visita)
    {
        if (string.IsNullOrWhiteSpace(texto)) { Transcricao.Text = "Não reconheci uma frase. Tente falar mais perto do microfone."; return; }
        Transcricao.Text = "Você: " + texto;
        try
        {
            var pedido = Jarvis.Core.ComandoRemotoVoz.Traduzir(texto);
            if (pedido is null) { Transcricao.Text = "Tente dizer “pausar música”, “próxima faixa” ou “abrir calculadora”."; return; }
            var argumento = pedido.Argumento;
            if (pedido.Nome is "abrir_app" or "fechar_app")
            {
                var apps = await App.Conexao.ListarAppsAsync();
                var match = Jarvis.Core.ComandoRemotoVoz.EncontrarApp(apps.Select(a => new Jarvis.Core.AppInfo(a.Id, a.Nome, a.ApelidoVoz, a.Aberto, a.EhJogo)), argumento ?? "");
                if (match is null) { Transcricao.Text = "Não identifiquei um único aplicativo em ‘" + argumento + "’. Confira seus apps selecionados ou escolha o aplicativo na aba Apps."; return; }
                argumento = match.Id;
            }
            if (visita.IsCancellationRequested) return;
            if (pedido.Risco && !await DisplayAlert("Confirmar comando", $"Executar no PC: {texto}?", "Executar", "Cancelar")) return;
            if (visita.IsCancellationRequested) return;
            var resp = await App.Conexao.ComandoAsync(pedido.Nome, argumento, pedido.Risco);
            if (visita.IsCancellationRequested) return;
            Transcricao.Text = "Jarvis: " + resp;
            try { await TextToSpeech.Default.SpeakAsync(resp, cancelToken: visita); } catch { }
        }
        catch (Exception ex) { Transcricao.Text = ex.Message; }
    }
}
