namespace Jarvis.Mobile.Views;
public sealed class EscolherAppsPage : ContentPage
{
    private readonly VerticalStackLayout _lista = new() { Spacing = 10 };
    private readonly Label _status = new() { Text = "Buscando aplicativos válidos…" };
    private readonly Dictionary<string, CheckBox> _checks = new();
    private readonly Button _salvar = new() { Text = "Salvar seleção", IsEnabled = false };
    public EscolherAppsPage()
    {
        Title = "Meus aplicativos";
        var root = new Grid { Padding = new Thickness(20, 16, 20, 20), RowSpacing = 12, RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        root.Add(_status, 0, 0); root.Add(new ScrollView { Content = _lista }, 0, 1);
        _salvar.Style = (Style)Application.Current!.Resources["Primario"];
        _salvar.Clicked += async (_, _) =>
        {
            if (!_salvar.IsEnabled) return;
            _salvar.IsEnabled = _lista.IsEnabled = false;
            try
            {
                var ids = _checks.Where(c => c.Value.IsChecked).Select(c => c.Key).ToArray();
                await App.Conexao.SalvarAppsAsync(ids);
                await Navigation.PopAsync();
            }
            catch (Exception ex) { _status.Text = ex.Message; }
            finally { _salvar.IsEnabled = _lista.IsEnabled = true; }
        };
        root.Add(_salvar, 0, 2);
        Content = root;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _salvar.IsEnabled = false;
        _lista.Clear();
        _checks.Clear();
        _status.Text = "Buscando aplicativos no PC…";
        try
        {
            var meus = (await App.Conexao.ListarAppsAsync()).Select(a => a.Id).ToHashSet(); var apps = await App.Conexao.ListarDisponiveisAsync();
            foreach (var app in apps) { var row = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 10 }; var check = new CheckBox { IsChecked = meus.Contains(app.Id) }; SemanticProperties.SetDescription(check, app.Nome); _checks[app.Id] = check; row.Add(check, 0); row.Add(new Label { Text = app.Nome, VerticalOptions = LayoutOptions.Center, MaxLines = 2 }, 1); _lista.Add(row); }
            _salvar.IsEnabled = _checks.Count > 0;
            _status.Text = _salvar.IsEnabled
                ? "Escolha os aplicativos que quer ver no PC e no celular."
                : "O PC não encontrou aplicativos disponíveis.";
        }
        catch (Exception ex) { _status.Text = ex.Message; }
    }
}
