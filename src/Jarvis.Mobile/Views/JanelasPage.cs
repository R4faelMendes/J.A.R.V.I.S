using Jarvis.Core;
using Microsoft.Maui.Controls.Shapes;
namespace Jarvis.Mobile.Views;

public sealed class JanelasPage : ContentPage
{
    private static readonly string[] Modelos = ["Metade", "TresColunas", "FocoLateral", "Grade2x2"];
    private static readonly string[] Nomes = ["Duas colunas", "Três colunas", "Foco e lateral", "Quatro quadrantes"];
    private static readonly Color Destaque = Color.FromArgb("#FF4545"), Linha = Color.FromArgb("#404044");
    private readonly VerticalStackLayout _painel = new() { Spacing = 12 };
    private readonly Label _status = new() { TextColor = Destaque, FontSize = 13 };
    private readonly ActivityIndicator _espera = new() { Color = Destaque };
    private readonly Dictionary<string, Quadro> _quadros = new();
    private List<JanelaRemota> _janelas = [];
    private List<MonitorInfo> _monitores = [];
    private MonitorInfo? _monitor;
    private JanelaRemota? _selecionada;
    private int? _destino;
    private bool _busy;

    private sealed class Quadro
    {
        public int Grade;
        public string Modelo => Modelos[Grade];
        public Dictionary<int, long> Papeis { get; } = new();
    }

    public JanelasPage()
    {
        Title = "Janelas do PC";
        var stack = new VerticalStackLayout { Padding = new Thickness(16, 12, 16, 26), MaximumWidthRequest = 760, Spacing = 8 };
        var topo = Colunas(3);
        topo.Add(Acao("Atualizar", "M19 9 A8 8 0 1 0 19 16 M19 3 V9 H13", CarregarAsync), 0);
        topo.Add(Acao("Abrir aplicativo", "M3 3 H10 V10 H3 Z M14 3 H21 V10 H14 Z M3 14 H10 V21 H3 Z M14 17 H21 M17.5 14 V21", () => Shell.Current.GoToAsync("//apps")), 1);
        topo.Add(Acao("Ver tela ao vivo", "M2 4 H22 V17 H2 Z M12 17 V21 M7 21 H17 M10 8 L15 10.5 L10 13 Z", () => Shell.Current.GoToAsync("tela")), 2);
        stack.Add(topo);
        stack.Add(_espera);
        stack.Add(_status);
        stack.Add(_painel);
        Content = new ScrollView { Content = stack };
    }

    protected override async void OnAppearing() { base.OnAppearing(); await CarregarAsync(); }

    private static Grid Colunas(int n)
    {
        var grid = new Grid { ColumnSpacing = 7, RowSpacing = 7 };
        for (int i = 0; i < n; i++) grid.ColumnDefinitions.Add(new(GridLength.Star));
        return grid;
    }

    private static Border Moldura(View content, string nome, bool marcada = false)
    {
        var borda = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Stroke = marcada ? Destaque : Linha, StrokeThickness = marcada ? 2 : 1,
            BackgroundColor = Color.FromArgb(marcada ? "#331719" : "#151517"),
            Padding = 5, MinimumHeightRequest = 48, MinimumWidthRequest = 48, Content = content
        };
        SemanticProperties.SetDescription(borda, nome);
        ToolTipProperties.SetText(borda, nome);
        return borda;
    }

    private static void Toque(View alvo, Action acao)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => acao();
        alvo.GestureRecognizers.Add(tap);
    }

    private static View Icone(string desenho, Color? cor = null) => new Microsoft.Maui.Controls.Shapes.Path
    {
        Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(desenho)!,
        Stroke = cor ?? Colors.White, StrokeThickness = 1.8, StrokeLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round, WidthRequest = 25, HeightRequest = 25,
        VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center, InputTransparent = true
    };

    private static Border Acao(string nome, string desenho, Func<Task> acao, bool forte = false)
    {
        var item = Moldura(Icone(desenho, forte ? Colors.Black : Colors.White), nome);
        if (forte) item.BackgroundColor = Destaque;
        Toque(item, async () => await acao());
        return item;
    }

    private static Grid Grade(string modelo, Func<int, View> celula, bool miniatura)
    {
        int n = GradeJanelas.Capacidade(modelo);
        var grid = Colunas(n == 4 ? 2 : n);
        if (modelo == "FocoLateral") grid.ColumnDefinitions[0].Width = new GridLength(2, GridUnitType.Star);
        grid.ColumnSpacing = grid.RowSpacing = miniatura ? 3 : 6;
        grid.RowDefinitions.Add(new(GridLength.Star));
        if (n == 4) grid.RowDefinitions.Add(new(GridLength.Star));
        for (int i = 0; i < n; i++)
            grid.Add(celula(i), i % grid.ColumnDefinitions.Count, i / grid.ColumnDefinitions.Count);
        return grid;
    }

    private void Desenhar()
    {
        _painel.Clear();
        _status.Text = null;
        if (_monitor is null) { _status.Text = "Nenhum monitor conectado."; return; }
        Quadro atual = _quadros[_monitor.Id];
        if (_monitores.Count > 1)
        {
            var telas = new HorizontalStackLayout { Spacing = 12, HorizontalOptions = LayoutOptions.Center };
            foreach (var m in _monitores)
            {
                var numero = new Label { Text = (_monitores.IndexOf(m) + 1).ToString(), HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center, TextColor = m == _monitor ? Destaque : Colors.White };
                var mini = Moldura(numero, m.Nome + (m.Principal ? ", principal" : ""), m == _monitor);
                mini.WidthRequest = m.Largura > m.Altura ? 78 : 50;
                Toque(mini, () => { _monitor = m; _destino = null; Desenhar(); });
                telas.Add(mini);
            }
            _painel.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = telas });
        }
        var layouts = Colunas(4);
        for (int i = 0; i < Modelos.Length; i++)
        {
            int idx = i;
            bool ativa = atual.Grade == idx;
            var desenho = Grade(Modelos[idx], _ => new BoxView { Color = ativa ? Destaque : Colors.LightGray, CornerRadius = 2 }, true);
            desenho.WidthRequest = 34; desenho.HeightRequest = 22;
            desenho.VerticalOptions = desenho.HorizontalOptions = LayoutOptions.Center;
            desenho.InputTransparent = true;
            var mini = Moldura(desenho, Nomes[idx], ativa);
            Toque(mini, () =>
            {
                if (atual.Grade == idx) return;
                var ids = atual.Papeis.OrderBy(p => p.Key).Take(GradeJanelas.Capacidade(Modelos[idx])).Select(p => p.Value).ToArray();
                atual.Papeis.Clear();
                for (int k = 0; k < ids.Length; k++) atual.Papeis[k] = ids[k];
                atual.Grade = idx; _destino = null; Desenhar();
            });
            layouts.Add(mini, i);
        }
        _painel.Add(layouts);

        var tela = Grade(atual.Modelo, pos =>
        {
            var janela = atual.Papeis.TryGetValue(pos, out long id) ? _janelas.FirstOrDefault(x => x.Id == id) : null;
            var nome = PosicoesGrade.Nomes(atual.Modelo)[pos];
            var casa = janela is null
                ? Moldura(Icone("M5 12 H19 M12 5 V19", _selecionada is null ? Linha : Destaque), nome, _destino == pos)
                : Papel(janela, nome);
            Toque(casa, () =>
            {
                if (_selecionada is not null) Posicionar(atual, pos, _selecionada.Id);
                else if (janela is not null) Selecionar(janela, atual);
                else { _destino = _destino == pos ? null : pos; Desenhar(); }
            });
            var drop = new DropGestureRecognizer { AllowDrop = true };
            drop.DragOver += (_, _) => casa.Stroke = Destaque;
            drop.DragLeave += (_, _) => casa.Stroke = _destino == pos || janela?.Id == _selecionada?.Id && janela != null ? Destaque : Linha;
            drop.Drop += (_, e) =>
            {
                if (e.Data.Properties.TryGetValue("janela", out var valor) && valor is long handle && _janelas.Any(j => j.Id == handle))
                    Posicionar(atual, pos, handle);
            };
            casa.GestureRecognizers.Add(drop);
            return casa;
        }, false);
        var quadro = Moldura(tela, _monitor.Nome);
        quadro.BackgroundColor = Colors.Black;
        quadro.Padding = 8; quadro.StrokeThickness = 3;
        bool retrato = _monitor.Altura > _monitor.Largura;
        quadro.HeightRequest = retrato ? 260 : 176;
        quadro.MaximumWidthRequest = retrato ? 190 : 530;
        var suporte = new VerticalStackLayout { Spacing = 0 };
        suporte.Add(quadro);
        suporte.Add(new BoxView { WidthRequest = 16, HeightRequest = 9, BackgroundColor = Linha, HorizontalOptions = LayoutOptions.Center });
        suporte.Add(new BoxView { WidthRequest = 90, HeightRequest = 4, BackgroundColor = Linha, HorizontalOptions = LayoutOptions.Center });
        _painel.Add(suporte);
        var aplicar = Acao("Aplicar posições no monitor " + _monitor.Nome, "M3 12 L9 18 L21 5", AplicarAsync, true);
        aplicar.IsEnabled = atual.Papeis.Count > 0;
        aplicar.Opacity = aplicar.IsEnabled ? 1 : .32;
        _painel.Add(aplicar);

        if (_selecionada is { } sel)
        {
            var acoes = Colunas(5);
            acoes.Add(Acao("Restaurar " + sel.Titulo, "M3 8 H16 V21 H3 Z M8 5 V3 H21 V16 H19", () => AcaoAsync("focar_janela", sel)), 0);
            acoes.Add(Acao("Minimizar", "M4 17 H20", () => AcaoAsync("minimizar_janela", sel)), 1);
            acoes.Add(Acao("Maximizar", "M4 4 H20 V20 H4 Z", () => AcaoAsync("maximizar_janela", sel)), 2);
            var retirar = Acao("Retirar da grade", "M4 4 H20 V10 M4 4 V20 H10 M12 16 H22 M18 12 L22 16 L18 20", () =>
            {
                Retirar(sel.Id); _selecionada = null; Desenhar(); return Task.CompletedTask;
            });
            retirar.IsEnabled = _quadros.Values.Any(q => q.Papeis.ContainsValue(sel.Id));
            retirar.Opacity = retirar.IsEnabled ? 1 : .32;
            acoes.Add(retirar, 3);
            acoes.Add(Acao("Fechar janela", "M5 5 L19 19 M5 19 L19 5", () => AcaoAsync("fechar_janela", sel)), 4);
            _painel.Add(acoes);
        }
        if (_janelas.Count == 0) _status.Text = "Nenhuma janela aberta.";
        var pilha = Colunas(4);
        for (int i = 0; i < _janelas.Count; i++)
        {
            if (i % 4 == 0) pilha.RowDefinitions.Add(new(new GridLength(76)));
            var janela = _janelas[i];
            var papel = Papel(janela, null);
            Toque(papel, () => Selecionar(janela, atual));
            pilha.Add(papel, i % 4, i / 4);
        }
        _painel.Add(pilha);
    }
    private Border Papel(JanelaRemota janela, string? posicao)
    {
        // O contrato do PC envia nomes e títulos, sem ícones nem imagens de janelas.
        string nome = string.IsNullOrWhiteSpace(janela.App) ? janela.Titulo : janela.App;
        var duplicadas = _janelas.Where(j => j.App == janela.App).ToList();
        string sigla = new string(nome.Where(char.IsLetterOrDigit).Take(2).ToArray()).ToUpperInvariant();
        if (sigla.Length == 0) sigla = "◇";
        if (duplicadas.Count > 1) sigla += "·" + (duplicadas.IndexOf(janela) + 1);
        bool usada = _quadros.Values.Any(q => q.Papeis.ContainsValue(janela.Id));
        var ficha = new Grid { InputTransparent = true };
        ficha.Add(new Label { Text = sigla, FontAttributes = FontAttributes.Bold, FontSize = 16, TextColor = Colors.Black,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center });
        ficha.Add(new BoxView { HeightRequest = 4, WidthRequest = 16, CornerRadius = 2,
            VerticalOptions = LayoutOptions.Start, HorizontalOptions = LayoutOptions.Start, Color = usada ? Destaque : Linha });
        var borda = Moldura(ficha, $"{posicao} {janela.App}, {janela.Titulo}".Trim(), _selecionada?.Id == janela.Id);
        borda.BackgroundColor = Color.FromArgb(_selecionada?.Id == janela.Id ? "#FFCECA" : "#E3E6EA");
        borda.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(5, 16, 5, 5) };
        SemanticProperties.SetHint(borda, "Toque para selecionar ou arraste para uma posição no monitor.");
        var drag = new DragGestureRecognizer { CanDrag = true };
        drag.DragStarting += (_, e) => e.Data.Properties["janela"] = janela.Id;
        borda.GestureRecognizers.Add(drag);
        return borda;
    }

    private void Selecionar(JanelaRemota janela, Quadro atual)
    {
        if (_destino is int pos) { Posicionar(atual, pos, janela.Id); return; }
        _selecionada = _selecionada?.Id == janela.Id ? null : janela;
        Desenhar();
    }

    private void Retirar(long id)
    {
        foreach (var q in _quadros.Values)
            foreach (int k in q.Papeis.Where(p => p.Value == id).Select(p => p.Key).ToArray())
                q.Papeis.Remove(k);
    }

    private void Posicionar(Quadro quadro, int pos, long id)
    {
        if (_busy) return;
        var origem = quadro.Papeis.FirstOrDefault(p => p.Value == id);
        if (origem.Value == id && origem.Key != pos && quadro.Papeis.TryGetValue(pos, out var outra))
            quadro.Papeis[origem.Key] = outra;
        Retirar(id);
        quadro.Papeis[pos] = id;
        _selecionada = null; _destino = null;
        Desenhar();
    }

    private void Ocupado(bool ocupado)
    {
        _busy = ocupado;
        _painel.IsEnabled = !ocupado;
        _espera.IsVisible = _espera.IsRunning = ocupado;
    }

    private async Task CarregarAsync()
    {
        if (_busy) return;
        Ocupado(true);
        try { await AtualizarAsync(); }
        catch (Exception ex) { _status.Text = ex.Message; }
        finally { Ocupado(false); }
    }

    private async Task AtualizarAsync()
    {
        var janelas = await App.Conexao.ListarJanelasAsync();
        var monitores = await App.Conexao.ListarMonitoresAsync();
        foreach (var m in _quadros.Keys.Where(id => !monitores.Any(m => m.Id == id)).ToArray()) _quadros.Remove(m);
        foreach (var m in monitores) _quadros.TryAdd(m.Id, new Quadro());
        foreach (var j in _janelas.Where(antiga => !janelas.Any(j => j.Id == antiga.Id && j.App == antiga.App))) Retirar(j.Id);
        _janelas = janelas;
        _monitores = monitores.OrderBy(m => m.X).ThenBy(m => m.Y).ToList();
        _monitor = _monitores.FirstOrDefault(m => m.Id == _monitor?.Id) ?? _monitores.FirstOrDefault(m => m.Principal) ?? _monitores.FirstOrDefault();
        _selecionada = null; _destino = null;
        Desenhar();
    }
    private async Task AcaoAsync(string comando, JanelaRemota janela)
    {
        if (_busy) return; Ocupado(true);
        try
        {
            var confirmado = comando == "fechar_janela";
            if (confirmado && !await DisplayAlert("Fechar janela", $"Fechar {janela.Titulo}? O aplicativo poderá pedir para salvar seu trabalho no PC.", "Fechar", "Cancelar")) return;
            var result = await App.Conexao.ComandoAsync(comando, janela.Id.ToString(), confirmado);
            if (result.StartsWith("Confirme") && !confirmado && await DisplayAlert("Permissão do PC", "Confirmar esta ação?", "Confirmar", "Cancelar")) result = await App.Conexao.ComandoAsync(comando, janela.Id.ToString(), true);
            await Task.Delay(300); await AtualizarAsync(); _status.Text = result;
        }
        catch (Exception ex) { _status.Text = ex.Message; }
        finally { Ocupado(false); }
    }
    private async Task AplicarAsync()
    {
        if (_busy) return; Ocupado(true);
        try
        {
            if (_monitor is null) return;
            var quadro = _quadros[_monitor.Id];
            var slots = quadro.Papeis.OrderBy(p => p.Key).ToArray();
            if (slots.Length == 0) return;
            var pedido = new PedidoLayout(quadro.Modelo, _monitor.Id, slots.Select(p => p.Value).ToArray(), slots.Select(p => p.Key).ToArray());
            ResultadoLayout result;
            try { result = await App.Conexao.OrganizarAsync(pedido, false); }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("Confirme"))
            { if (!await DisplayAlert("Organizar janelas", "Confirmar a aplicação da grade no PC?", "Aplicar", "Cancelar")) return; result = await App.Conexao.OrganizarAsync(pedido, true); }
            _status.Text = result.Avisos.Count > 0 ? string.Join(" ", result.Avisos) : "✓";
        }
        catch (Exception ex) { _status.Text = ex.Message; }
        finally { Ocupado(false); }
    }
}
