namespace Jarvis.Mobile.Views;

public partial class InicioPage : ContentPage
{
    public InicioPage() => InitializeComponent();

    protected override void OnAppearing()
    {
        base.OnAppearing(); Reator.Ativar(true); Player.Ativar(true); App.Conexao.EstadoMudou += Estado; App.Conexao.IniciarMonitor();
        Estado(this, App.Conexao.Conectado ? "Online" : "Offline");
    }
    protected override void OnDisappearing() { Reator.Ativar(false); Player.Ativar(false); App.Conexao.EstadoMudou -= Estado; base.OnDisappearing(); }
    private void Estado(object? sender, string text) => MainThread.BeginInvokeOnMainThread(() => { Status.Text = App.Conexao.Conectado ? "Conectado" : App.Conexao.PcAtivo is null ? "Adicione um computador" : "Sem conexão"; Status.TextColor = Color.FromArgb(App.Conexao.Conectado ? "#FF4545" : "#BBBBBB"); PcLinha.Text = App.Conexao.Identidade?.Nome ?? "Pareie seu computador"; });

    private async void LigarPc(object? s, EventArgs e)
    {
        try { await App.Conexao.AcordarAsync(); App.Conexao.IniciarMonitor(); await DisplayAlert("Wake-on-LAN", "Pacote enviado. A conexão será restabelecida quando o PC e o Jarvis iniciarem. A placa de rede e a BIOS precisam permitir Wake-on-LAN.", "OK"); }
        catch (Exception ex) { await DisplayAlert("Wake-on-LAN", ex.Message, "OK"); }
    }

    private async void MeusPcs(object? s, EventArgs e) => await Shell.Current.GoToAsync("//meus-pcs");
    private async void Calendario(object? s, EventArgs e) => await Shell.Current.GoToAsync("agenda?modo=calendario");
    private async void Agenda(object? s, EventArgs e) => await Shell.Current.GoToAsync("agenda");
    private async void Painel(object? s, EventArgs e) => await Shell.Current.GoToAsync("painel-atalhos");
    private async void Falar(object? s, EventArgs e) => await Shell.Current.GoToAsync("falar");
    private async void Controles(object? s, EventArgs e) => await Shell.Current.GoToAsync("janelas");
    private async void Apps(object? s, EventArgs e) => await Shell.Current.GoToAsync("//apps");
    private async void Desempenho(object? s, EventArgs e) => await Shell.Current.GoToAsync("desempenho");
    private async void TelaAoVivo(object? s, EventArgs e) => await Shell.Current.GoToAsync("tela");
}
