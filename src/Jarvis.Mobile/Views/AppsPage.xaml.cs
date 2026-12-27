using Jarvis.Mobile.Services;
namespace Jarvis.Mobile.Views;
public partial class AppsPage : ContentPage
{
    private List<AppRemoto> _apps = new();
    private string _busca = "";
    private bool _ocupado;
    private int _visita;
    public AppsPage() => InitializeComponent();
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var visita = ++_visita;
        _apps.Clear();
        Lista.ItemsSource = null;
        Estado.Text = "Buscando aplicativos no PC…";
        try
        {
            var apps = await App.Conexao.ListarAppsAsync();
            if (visita != _visita) return;
            _apps = apps;
            Atualizar();
        }
        catch
        {
            if (visita == _visita) Estado.Text = "Não foi possível consultar o PC. Verifique a conexão e o pareamento.";
        }
    }
    protected override void OnDisappearing()
    {
        _visita++;
        base.OnDisappearing();
    }
    private void Atualizar()
    {
        var filtrados = _apps.Where(a => a.Nome.Contains(_busca, StringComparison.OrdinalIgnoreCase)).ToList();
        Lista.ItemsSource = filtrados;
        if (_apps.Count > 0)
            Estado.Text = filtrados.Count == 1 ? "1 aplicativo" : $"{filtrados.Count} aplicativos";
        else Estado.Text = "Toque em Escolher apps para montar a lista.";
    }
    private void Filtrar(object? s, TextChangedEventArgs e) { _busca = e.NewTextValue ?? ""; if (_apps.Count > 0) Atualizar(); }
    private async void EscolherApps(object? s, EventArgs e) => await Navigation.PushAsync(new EscolherAppsPage());
    private async void Abrir(object? s, EventArgs e) => await Executar(s, false);
    private async void Fechar(object? s, EventArgs e) => await Executar(s, true);
    private async Task Executar(object? sender, bool fechar)
    {
        if (_ocupado || (sender as Button)?.BindingContext is not AppRemoto app) return;
        _ocupado = true;
        Lista.IsEnabled = false;
        try
        {
            if (!await DisplayAlert("Jarvis", fechar ? $"Fechar {app.Nome}? Salve seu trabalho no PC antes de continuar." : $"Abrir {app.Nome} no computador?", "Confirmar", "Cancelar")) return;
            Estado.Text = await App.Conexao.ComandoAsync(fechar ? "fechar_app" : "abrir_app", app.Id, true);
        }
        catch { Estado.Text = "Não foi possível executar. Confira se o PC está conectado."; }
        finally { _ocupado = false; Lista.IsEnabled = true; }
    }
}
