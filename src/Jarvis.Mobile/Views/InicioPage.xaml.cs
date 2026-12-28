namespace Jarvis.Mobile.Views;

public partial class InicioPage : ContentPage
{
    private bool _visivel;
    private bool _duasColunas;

    public InicioPage()
    {
        InitializeComponent();
        SizeChanged += (_, _) =>
        {
            var largo = Width >= 690;
            if (_duasColunas == largo) return;
            _duasColunas = largo;
            LayoutInicio.ColumnSpacing = largo ? 18 : 0;
            LayoutInicio.ColumnDefinitions[1].Width = largo ? GridLength.Star : new GridLength(0);
            Grid.SetColumn(PainelPc, largo ? 1 : 0);
            Grid.SetRow(PainelPc, largo ? 0 : 1);
            Reator.HeightRequest = largo ? 320 : 200;
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _visivel = true;
        Reator.Ativar(true);
        Player.Ativar(true);
        App.Conexao.EstadoMudou += Estado;
        App.Conexao.TelemetriaMudou += Medir;
        App.Conexao.IniciarMonitor();
        Estado(this, "");
    }

    protected override void OnDisappearing()
    {
        _visivel = false;
        Reator.Ativar(false);
        Player.Ativar(false);
        App.Conexao.EstadoMudou -= Estado;
        App.Conexao.TelemetriaMudou -= Medir;
        base.OnDisappearing();
    }

    private void Estado(object? sender, string text) => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (!_visivel) return;
        var conectado = App.Conexao.Conectado;
        Status.Text = conectado ? "● Conectado" : "Sem conexão";
        Status.TextColor = Color.FromArgb(conectado ? "#FF4545" : "#BBBBBB");
        PcLinha.Text = App.Conexao.Identidade?.Nome ?? "Computador";
        Hoje.Text = DateTime.Today.ToString("dddd, d 'de' MMMM", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        AtualizarMedidores();
    });

    private void Medir(object? sender, Jarvis.Core.TelemetriaPc t) => MainThread.BeginInvokeOnMainThread(AtualizarMedidores);

    private void AtualizarMedidores()
    {
        if (!_visivel) return;
        var t = App.Conexao.Conectado ? App.Conexao.Telemetria : null;
        static void Aplicar(Label texto, ProgressBar barra, double? leitura)
        {
            var valor = leitura is double v && double.IsFinite(v) ? Math.Clamp(v, 0, 100) : (double?)null;
            texto.Text = valor.HasValue ? $"{valor:0}%" : "—";
            barra.Progress = (valor ?? 0) / 100;
        }
        Aplicar(Cpu, BarraCpu, t?.Cpu);
        Aplicar(Ram, BarraRam, t?.Memoria);
    }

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
