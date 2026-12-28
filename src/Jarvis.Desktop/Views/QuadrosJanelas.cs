using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Jarvis.Core;

namespace Jarvis.Desktop.Views.Pages;

internal sealed class QuadrosJanelas : Grid
{
    private const string Formato = "Jarvis.Janela";
    private static readonly (string Modelo, string Nome)[] Opcoes =
    [
        ("Metade", "Duas colunas"), ("TresColunas", "Três colunas"),
        ("FocoLateral", "Principal e lateral"), ("Grade2x2", "Quatro quadrantes")
    ];
    private sealed class Quadro
    {
        public string Modelo = "Metade";
        public Dictionary<int, WindowInfo> Papeis { get; } = [];
    }
    private readonly IWindowController _controle;
    private readonly Action<string> _aviso;
    private readonly Dictionary<string, Quadro> _quadros = [];
    private readonly StackPanel _tela = new() { Margin = new Thickness(0, 0, 24, 0) };
    private readonly StackPanel _acoes = new();
    private readonly WrapPanel _fichas = new();
    private IReadOnlyList<WindowInfo> _janelas = [];
    private IReadOnlyList<MonitorInfo> _monitores = [];
    private MonitorInfo? _monitor;
    private WindowInfo? _selecionada, _arrastando;
    private int? _destino;

    public QuadrosJanelas(IWindowController controle, Action<string> aviso)
    {
        _controle = controle;
        _aviso = aviso;
        ColumnDefinitions.Add(new() { Width = new GridLength(1.45, GridUnitType.Star) });
        ColumnDefinitions.Add(new() { MinWidth = 324 });
        Children.Add(new ScrollViewer { Content = _tela, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var lateral = new DockPanel();
        SetColumn(lateral, 1);
        Children.Add(lateral);
        DockPanel.SetDock(_acoes, Dock.Top);
        lateral.Children.Add(_acoes);
        lateral.Children.Add(new ScrollViewer { Content = _fichas, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Loaded += (_, _) => Atualizar();
    }

    private static Button Botao(string nome, object conteudo, Action executar, bool marcado = false)
    {
        var b = new Button { Content = conteudo, ToolTip = nome, Margin = new Thickness(3), Padding = new Thickness(10, 6, 10, 6) };
        AutomationProperties.SetName(b, nome);
        if (marcado) b.SetResourceReference(Control.BorderBrushProperty, "AcaoCiano");
        b.Click += (_, _) => executar();
        return b;
    }

    private static Grid Grade(string modelo, Func<int, FrameworkElement> celula)
    {
        var n = GradeJanelas.Capacidade(modelo);
        var cols = n == 4 ? 2 : n;
        var grade = new Grid();
        for (int i = 0; i < cols; i++)
            grade.ColumnDefinitions.Add(new() { Width = new GridLength(i == 0 && modelo == "FocoLateral" ? 2 : 1, GridUnitType.Star) });
        for (int i = 0; i < n / cols; i++) grade.RowDefinitions.Add(new());
        for (int i = 0; i < n; i++)
        {
            var casa = celula(i);
            SetColumn(casa, i % cols); SetRow(casa, i / cols);
            grade.Children.Add(casa);
        }
        return grade;
    }

    private void Atualizar()
    {
        try
        {
            _janelas = _controle.ListarJanelas();
            _monitores = _controle.ListarMonitores().OrderBy(m => m.X).ThenBy(m => m.Y).ToList();
            foreach (var id in _quadros.Keys.Where(id => !_monitores.Any(m => m.Id == id)).ToArray())
                _quadros.Remove(id);
            foreach (var m in _monitores)
            {
                _quadros.TryAdd(m.Id, new());
                var slots = _quadros[m.Id].Papeis;
                foreach (var (pos, antiga) in slots.ToArray())
                {
                    var atual = _janelas.FirstOrDefault(j => j.Handle == antiga.Handle && j.App == antiga.App);
                    if (atual == null) slots.Remove(pos); else slots[pos] = atual;
                }
            }
            _monitor = _monitores.FirstOrDefault(m => m.Id == _monitor?.Id)
                ?? _monitores.FirstOrDefault(m => m.Principal) ?? _monitores.FirstOrDefault();
            _selecionada = null; _destino = null;
            Desenhar();
        }
        catch (Exception ex) { _aviso(ex.Message); }
    }

    private void Desenhar()
    {
        _tela.Children.Clear(); _fichas.Children.Clear(); _acoes.Children.Clear();
        _acoes.Children.Add(Botao("Atualizar janelas e monitores", "Atualizar janelas", Atualizar));
        if (_monitor is null) { _tela.Children.Add(new TextBlock { Text = "Nenhum monitor conectado." }); return; }
        var monitor = _monitor;
        var quadro = _quadros[monitor.Id];
        var telas = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var m in _monitores)
        {
            var numero = telas.Children.Count + 1;
            telas.Children.Add(Botao(m.Nome + (m.Principal ? " · principal" : ""), $"Monitor {numero}", () =>
            {
                _monitor = m; _destino = null; Desenhar();
            }, m == monitor));
        }
        _tela.Children.Add(telas);
        var layouts = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 10) };
        foreach (var (modelo, nome) in Opcoes)
        {
            var mini = Grade(modelo, _ =>
            {
                var bloco = new Border { CornerRadius = new CornerRadius(1.5), Margin = new Thickness(1.5) };
                bloco.SetResourceReference(Border.BackgroundProperty, modelo == quadro.Modelo ? "AcaoCiano" : "TextoNevoa");
                return bloco;
            });
            mini.Width = 39; mini.Height = 24;
            layouts.Children.Add(Botao(nome, mini, () =>
            {
                if (modelo == quadro.Modelo) return;
                var ids = quadro.Papeis.OrderBy(p => p.Key).Take(GradeJanelas.Capacidade(modelo)).ToArray();
                quadro.Modelo = modelo; quadro.Papeis.Clear();
                for (int i = 0; i < ids.Length; i++) quadro.Papeis[i] = ids[i].Value;
                _destino = null; Desenhar();
            }, quadro.Modelo == modelo));
        }
        _tela.Children.Add(layouts);
        var moldura = new Border
        {
            CornerRadius = new CornerRadius(14), Padding = new Thickness(7), BorderThickness = new Thickness(3),
            Height = monitor.Altura > monitor.Largura ? 300 : 235,
            MaxWidth = monitor.Altura > monitor.Largura ? 200 : 540,
            Child = Grade(quadro.Modelo, pos => Casa(quadro, pos))
        };
        moldura.SetResourceReference(Border.BorderBrushProperty, "BordaLinha");
        _tela.Children.Add(moldura);
        foreach (var (largura, altura) in new[] { (24, 12), (110, 5) })
        {
            var pe = new Border { Width = largura, Height = altura, CornerRadius = new CornerRadius(2) };
            pe.SetResourceReference(Border.BackgroundProperty, "BordaLinha");
            _tela.Children.Add(pe);
        }
        var aplicar = Botao("Aplicar posições em " + monitor.Nome, "Aplicar posições", () => Aplicar(monitor, quadro));
        aplicar.Style = (Style)FindResource("BotaoPrimario");
        aplicar.IsEnabled = quadro.Papeis.Count > 0;
        aplicar.Margin = new Thickness(0, 16, 0, 0);
        aplicar.HorizontalAlignment = HorizontalAlignment.Center;
        _tela.Children.Add(aplicar);
        if (_selecionada is { } sel) MostrarAcoes(sel);
        foreach (var janela in _janelas)
        {
            var ficha = Ficha(janela, () =>
            {
                if (_destino is int pos) Posicionar(quadro, pos, janela);
                else { _selecionada = _selecionada == janela ? null : janela; Desenhar(); }
            });
            ficha.Width = 95; ficha.Height = 76;
            _fichas.Children.Add(ficha);
        }
        if (_janelas.Count == 0) _fichas.Children.Add(new TextBlock { Text = "Nenhuma janela aberta." });
    }

    private Button Casa(Quadro quadro, int pos)
    {
        quadro.Papeis.TryGetValue(pos, out var janela);
        var nome = PosicoesGrade.Nomes(quadro.Modelo)[pos];
        void Escolher()
        {
            if (_selecionada != null) Posicionar(quadro, pos, _selecionada);
            else
            {
                if (janela is not null) { _selecionada = janela; _destino = null; }
                else _destino = _destino == pos ? null : pos;
                Desenhar();
            }
        }
        var casa = janela is null
            ? Botao(nome, new TextBlock { Text = "+", FontSize = 28 }, Escolher, _destino == pos)
            : Ficha(janela, Escolher);
        casa.AllowDrop = true;
        casa.DragOver += (_, e) =>
        {
            var aceita = _arrastando != null && e.Data.GetDataPresent(Formato);
            if (aceita) casa.SetResourceReference(Control.BorderBrushProperty, "AcaoCiano");
            e.Effects = aceita ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        };
        casa.DragLeave += (_, _) =>
        {
            if (_destino != pos && (janela == null || _selecionada != janela)) casa.ClearValue(Control.BorderBrushProperty);
        };
        casa.Drop += (_, e) =>
        {
            e.Handled = true;
            if (_arrastando != null && e.Data.GetDataPresent(Formato)) Posicionar(quadro, pos, _arrastando);
        };
        return casa;
    }

    private Button Ficha(WindowInfo janela, Action clique)
    {
        var nome = string.IsNullOrWhiteSpace(janela.App) ? janela.Titulo : janela.App;
        var sigla = new string(nome.Where(char.IsLetterOrDigit).Take(2).ToArray()).ToUpperInvariant();
        var grupo = _janelas.Where(j => j.App == janela.App).ToList();
        if (grupo.Count > 1) sigla += "·" + (grupo.IndexOf(janela) + 1);
        var usada = _quadros.Values.Any(q => q.Papeis.ContainsValue(janela));
        var papel = new StackPanel();
        var marca = new Border { Width = 18, Height = 4, Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(2) };
        marca.SetResourceReference(Border.BackgroundProperty, usada ? "AcaoCiano" : "BordaLinha");
        papel.Children.Add(marca);
        papel.Children.Add(new TextBlock { Text = sigla, FontSize = 16, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center });
        papel.Children.Add(new TextBlock { Text = nome, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center, MaxWidth = 72 });
        var botao = Botao(janela.Titulo, papel, clique, janela == _selecionada);
        botao.Cursor = Cursors.Hand;
        Point? inicio = null;
        botao.PreviewMouseLeftButtonDown += (_, e) => inicio = e.GetPosition(botao);
        botao.PreviewMouseLeftButtonUp += (_, _) => inicio = null;
        botao.PreviewMouseMove += (_, e) =>
        {
            if (inicio is not Point origem || e.LeftButton != MouseButtonState.Pressed || !botao.IsMouseCaptured) return;
            var delta = e.GetPosition(botao) - origem;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            inicio = null;
            botao.ReleaseMouseCapture();
            _arrastando = janela;
            try { DragDrop.DoDragDrop(botao, new DataObject(Formato, janela.Titulo), DragDropEffects.Move); }
            finally { _arrastando = null; }
        };
        return botao;
    }

    private void MostrarAcoes(WindowInfo janela)
    {
        var acoes = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        void Acao(string nome, string forma, Action executar)
        {
            var icone = new System.Windows.Shapes.Path { Data = Geometry.Parse(forma), StrokeThickness = 1.6,
                Width = 24, Height = 24, Stretch = Stretch.None };
            icone.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, nome == "Fechar" ? "TextoPerigo" : "TextoGelo");
            acoes.Children.Add(Botao(nome, icone, () =>
            {
                try { executar(); }
                catch (Exception ex) { _aviso(ex.Message); }
            }));
        }
        Acao("Restaurar", "M3 8 H16 V21 H3 Z M8 5 V3 H21 V16 H19", () => _controle.TrazerParaFrente(janela.Handle));
        Acao("Minimizar", "M4 17 H20", () => _controle.Minimizar(janela.Handle));
        Acao("Maximizar", "M4 4 H20 V20 H4 Z", () => _controle.Maximizar(janela.Handle));
        Acao("Retirar da grade", "M4 4 H20 V10 M4 4 V20 H10 M12 16 H22 M18 12 L22 16 L18 20",
            () => { Retirar(janela); _selecionada = null; Desenhar(); });
        Acao("Fechar", "M5 5 L19 19 M5 19 L19 5", () =>
        {
            if (MessageBox.Show($"Fechar {janela.Titulo}? O aplicativo pode pedir para salvar seu trabalho.",
                "Fechar janela", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            _controle.Fechar(janela.Handle);
            Atualizar();
        });
        _acoes.Children.Add(acoes);
    }

    private void Retirar(WindowInfo janela)
    {
        foreach (var q in _quadros.Values)
            foreach (var p in q.Papeis.Where(p => p.Value.Handle == janela.Handle).ToArray()) q.Papeis.Remove(p.Key);
    }

    private void Posicionar(Quadro quadro, int pos, WindowInfo janela)
    {
        var origem = quadro.Papeis.FirstOrDefault(p => p.Value == janela);
        if (origem.Value != null && origem.Key != pos && quadro.Papeis.TryGetValue(pos, out var outra))
            quadro.Papeis[origem.Key] = outra;
        Retirar(janela);
        quadro.Papeis[pos] = janela;
        _selecionada = null; _destino = null;
        Desenhar();
    }

    private void Aplicar(MonitorInfo monitor, Quadro quadro)
    {
        try
        {
            var slots = quadro.Papeis.OrderBy(p => p.Key).ToArray();
            var atuais = _controle.ListarJanelas();
            if (slots.Any(p => !atuais.Any(j => j.Handle == p.Value.Handle && j.App == p.Value.App)))
            {
                Atualizar();
                _aviso("Uma janela foi fechada. Revise as posições antes de aplicar.");
                return;
            }
            var resultado = _controle.Organizar(new(quadro.Modelo, monitor.Id,
                slots.Select(p => (long)p.Value.Handle).ToArray(), slots.Select(p => p.Key).ToArray()));
            _aviso(resultado.Avisos.Count > 0 ? string.Join(" ", resultado.Avisos)
                : resultado.Movidas == 1 ? "Uma janela organizada." : $"{resultado.Movidas} janelas organizadas.");
        }
        catch (Exception ex) { _aviso(ex.Message); }
    }
}
