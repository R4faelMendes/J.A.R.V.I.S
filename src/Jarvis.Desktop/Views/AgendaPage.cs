using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views.Pages;
public sealed class AgendaPage(bool calendario = false) : PaginaBase("Seus compromissos", calendario ? "Calendário" : "Agenda")
{
    private readonly IAgendaService _agenda = ServicosAplicacao.Agenda;
    private readonly Grid _calendar = new() { Margin = new Thickness(0, 0, 22, 0) };
    private DateTime _day = DateTime.Today;
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly StackPanel _items = new();
    private readonly StackPanel _board = new();
    private readonly TextBox _search = new() { MinWidth = 180, MaxWidth = 320, ToolTip = "Buscar compromisso" };
    private readonly bool _quadro = !calendario;
    private Grid? _calendarRoot;
    private string? _movido;
    private string? _arrastando;
    private static bool Animar => !ConfiguracaoApp.ReduzirAnimacoes && !ConfiguracaoApp.ModoEconomico &&
        !ConfiguracaoApp.ModoDiscretoAtivo && SystemParameters.ClientAreaAnimation;

    private sealed class Previa : Adorner
    {
        private readonly VisualBrush _imagem;
        private readonly Rect _tamanho;
        internal Previa(UIElement quadro, FrameworkElement cartao) : base(quadro)
        {
            IsHitTestVisible = false;
            _imagem = new VisualBrush(cartao);
            _tamanho = new Rect(0, 0, cartao.ActualWidth, cartao.ActualHeight);
            Opacity = .85;
        }
        internal void Deslocar(Point ponto, Point origem)
        {
            RenderTransform = new TranslateTransform(ponto.X - origem.X, ponto.Y - origem.Y);
        }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new RotateTransform(-2, _tamanho.Width / 2, _tamanho.Height / 2));
            dc.DrawRectangle(_imagem, null, _tamanho);
            dc.Pop();
        }
    }

    private void PrepararArraste(Border card, string id)
    {
        Point? inicio = null;
        card.MouseLeftButtonDown += (_, e) => inicio = e.GetPosition(card);
        card.MouseLeftButtonUp += (_, _) => inicio = null;
        card.MouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed) { inicio = null; return; }
            if (inicio is not Point origem || _arrastando != null) return;
            var delta = e.GetPosition(card) - origem;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            inicio = null;
            var camada = Animar ? AdornerLayer.GetAdornerLayer(_board) : null;
            var previa = camada is null ? null : new Previa(_board, card);
            void Seguir(object sender, DragEventArgs args) => previa?.Deslocar(args.GetPosition(_board), origem);
            _arrastando = id;
            try
            {
                if (previa != null)
                {
                    previa.Deslocar(e.GetPosition(_board), origem);
                    camada!.Add(previa);
                    _board.PreviewDragOver += Seguir;
                }
                DragDrop.DoDragDrop(card, new DataObject("Jarvis.Compromisso", id), DragDropEffects.Move);
            }
            finally
            {
                _arrastando = null;
                _board.PreviewDragOver -= Seguir;
                if (previa != null) camada!.Remove(previa);
            }
        };
    }

    private bool Aceitar(DragEventArgs args) => _arrastando != null &&
        args.Data.GetData("Jarvis.Compromisso") is string id && id == _arrastando;
    private int _direcao;
    private static void Entrada(FrameworkElement alvo, double deslocamento)
    {
        alvo.BeginAnimation(OpacityProperty, null);
        alvo.RenderTransform = Transform.Identity;
        if (!Animar) return;
        var movimento = new TranslateTransform();
        alvo.RenderTransform = movimento;
        var curva = new CubicEase { EasingMode = EasingMode.EaseOut };
        var tempo = TimeSpan.FromMilliseconds(220);
        movimento.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(deslocamento, 0, tempo)
            { EasingFunction = curva, FillBehavior = FillBehavior.Stop });
        alvo.BeginAnimation(OpacityProperty, new DoubleAnimation(.25, 1, tempo)
            { EasingFunction = curva, FillBehavior = FillBehavior.Stop });
    }

    internal void AbrirDia(DateTime dia)
    {
        if (!AgendaDatas.PodeSelecionar(dia, DateTime.Today)) return;
        _day = dia.Date;
        _month = new DateTime(dia.Year, dia.Month, 1);
        Carregar();
        Entrada(_items, 14);
    }

    protected override void Montar(Grid container)
    {
        container.RowDefinitions.Add(new() { Height = GridLength.Auto }); container.RowDefinitions.Add(new());
        var toolbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        Button Acao(string texto, Action executar)
        {
            var botao = new Button { Content = texto, Margin = new Thickness(0, 0, 8, 8), MinHeight = 40 };
            botao.Click += (_, _) => executar();
            toolbar.Children.Add(botao);
            return botao;
        }
        Acao("Novo compromisso", () => Editar(null)).Style = (Style)FindResource("BotaoPrimario");
        if (_quadro) Acao("Calendário", () => Navegar(PageType.Calendario));
        else
        {
            Acao("Hoje", () => AbrirDia(DateTime.Today));
            Acao("Quadro", () => Navegar(PageType.Agenda));
        }
        Acao("Atualizar", Carregar);
        Acao("Resumo do dia", () => Navegar(PageType.ResumoDia));
        var busca = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        var dica = new TextBlock { Text = "Buscar no quadro", Margin = new Thickness(12, 0, 0, 0),
            IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
        dica.SetResourceReference(TextBlock.ForegroundProperty, "TextoNevoa");
        _search.Padding = new Thickness(12, 8, 12, 8);
        _search.MinHeight = 40;
        System.Windows.Automation.AutomationProperties.SetName(_search, "Buscar no quadro");
        busca.Children.Add(_search);
        busca.Children.Add(dica);
        _search.TextChanged += (_, _) =>
        {
            dica.Visibility = _search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            DesenharQuadro();
        };
        if (_quadro) toolbar.Children.Add(busca);
        container.Children.Add(toolbar);
        _calendarRoot = new Grid(); _calendarRoot.ColumnDefinitions.Add(new() { Width = new GridLength(2.4, GridUnitType.Star) }); _calendarRoot.ColumnDefinitions.Add(new() { MinWidth = 260 });
        _calendarRoot.Children.Add(_calendar); var details = new ScrollViewer { Content = _items, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetColumn(details, 1); _calendarRoot.Children.Add(details);
        Grid.SetRow(_calendarRoot, 1); container.Children.Add(_calendarRoot);
        Grid.SetRow(_board, 1); container.Children.Add(_board); Carregar();
    }
    private void Mover(Compromisso item, EtapaCompromisso etapa)
    {
        if (item.Etapa == etapa) return;
        try
        {
            _agenda.Salvar(item with { Etapa = etapa });
            _movido = item.Id;
            _direcao = etapa > item.Etapa ? -1 : 1;
            Carregar();
        }
        catch (Exception ex) { MostrarToast(ex.Message); }
        finally { _movido = null; }
    }
    private void DesenharQuadro()
    {
        _board.Children.Clear(); if (!_quadro) return;
        var items = _agenda.Listar().Where(c => !c.Excluido && (string.IsNullOrWhiteSpace(_search.Text) || (c.Titulo + " " + c.Notas).Contains(_search.Text, StringComparison.CurrentCultureIgnoreCase))).ToArray();
        var columns = new Grid();
        foreach (var etapa in Enum.GetValues<EtapaCompromisso>()) {
            columns.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star), MinWidth = 270 });
            var list = new StackPanel(); var values = items.Where(c => c.Etapa == etapa).ToArray();
            var title = etapa == EtapaCompromisso.Planejado ? "A fazer" : etapa == EtapaCompromisso.EmAndamento ? "Em andamento" : "Concluídos";
            list.Children.Add(new TextBlock { Text = $"{title}   {values.Length}", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 4, 0, 18), Foreground = (Brush)Application.Current.Resources["TextoGelo"] });
            foreach (var item in values.OrderBy(c => c.Inicio)) {
                var body = new StackPanel();
                var date = new TextBlock { Text = item.Inicio.LocalDateTime.ToString("dd MMM · HH:mm", CultureInfo.GetCultureInfo("pt-BR")), FontSize = 11, Margin = new Thickness(0, 0, 0, 10) }; date.SetResourceReference(TextBlock.ForegroundProperty, item.Fim < DateTimeOffset.Now && etapa != EtapaCompromisso.Concluido ? "CorOuro" : "AcaoCiano"); body.Children.Add(date);
                body.Children.Add(new TextBlock { Text = item.Titulo, FontSize = 17, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.Resources["TextoGelo"] });
                if (!string.IsNullOrWhiteSpace(item.Notas)) body.Children.Add(new TextBlock { Text = item.Notas, TextWrapping = TextWrapping.Wrap, MaxHeight = 70, Margin = new Thickness(0, 10, 0, 12), Foreground = (Brush)Application.Current.Resources["TextoNevoa"] });
                var buttons = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
                var edit = new Button { Content = "Editar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 0, 6, 4) }; edit.Click += (_, _) => Editar(item); buttons.Children.Add(edit);
                var next = new Button { Content = etapa == EtapaCompromisso.Planejado ? "Iniciar" : etapa == EtapaCompromisso.EmAndamento ? "Concluir" : "Reabrir", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 0, 0, 4) }; next.Click += (_, _) => Mover(item, etapa == EtapaCompromisso.Concluido ? EtapaCompromisso.Planejado : (EtapaCompromisso)((int)etapa + 1)); buttons.Children.Add(next); body.Children.Add(buttons);
                var card = CriarCardVidro(conteudo: body); card.Padding = new Thickness(16); card.CornerRadius = new CornerRadius(12); card.Cursor = System.Windows.Input.Cursors.Hand;
                PrepararArraste(card, item.Id);
                list.Children.Add(card);
                if (item.Id == _movido)
                {
                    Entrada(card, _direcao * 54);
                    card.Loaded += (_, _) => card.BringIntoView();
                }
            }
            if (values.Length == 0) list.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(_search.Text) ? "Arraste um cartão para esta lista." : "Nenhum resultado nesta lista.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 10, 4, 20), Foreground = (Brush)Application.Current.Resources["TextoNevoa"] });
            var lane = new Border { Child = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 750 }, Padding = new Thickness(12), Margin = new Thickness(0, 0, 12, 0), CornerRadius = new CornerRadius(14), AllowDrop = true, MinHeight = 320 }; lane.SetResourceReference(Border.BackgroundProperty, "PainelVidroEscuroFundo");
            lane.BorderThickness = new Thickness(2);
            lane.BorderBrush = Brushes.Transparent;
            lane.DragEnter += (_, e) =>
            {
                if (Aceitar(e)) lane.SetResourceReference(Border.BorderBrushProperty, "AcaoCiano");
            };
            lane.DragLeave += (_, _) => lane.BorderBrush = Brushes.Transparent;
            lane.DragOver += (_, e) =>
            {
                e.Effects = Aceitar(e) ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            };
            lane.Drop += (_, e) =>
            {
                lane.BorderBrush = Brushes.Transparent;
                e.Handled = true;
                if (Aceitar(e) && items.FirstOrDefault(i => i.Id == _arrastando) is { } item) Mover(item, etapa);
            };
            Grid.SetColumn(lane, (int)etapa); columns.Children.Add(lane);
        }
        _board.Children.Add(new ScrollViewer { Content = columns, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
    private void Carregar()
    {
        if (_calendarRoot is not null) _calendarRoot.Visibility = _quadro ? Visibility.Collapsed : Visibility.Visible;
        _board.Visibility = _quadro ? Visibility.Visible : Visibility.Collapsed; DesenharQuadro();
        if (_quadro) return;
        if (_day < DateTime.Today) _day = DateTime.Today;
        _items.Children.Clear(); var day = _day; DesenharCalendario();
        _items.Children.Add(new TextBlock { Text = day.ToString("dddd, dd 'de' MMMM", CultureInfo.GetCultureInfo("pt-BR")), FontSize = 22, Foreground = (Brush)FindResource("TextoGelo"), Margin = new Thickness(0, 0, 0, 18) });
        var events = _agenda.Listar().Where(c => !c.Excluido && c.Inicio.LocalDateTime.Date <= day && c.Fim.LocalDateTime.Date >= day).ToArray();
        if (events.Length == 0) _items.Children.Add(new TextBlock { Text = "Nenhum compromisso neste dia.", Foreground = (Brush)FindResource("TextoNevoa") });
        foreach (var item in events)
        {
            var row = new StackPanel(); row.Children.Add(new TextBlock { Text = item.Titulo, FontSize = 18, Foreground = (Brush)FindResource("TextoGelo"), TextWrapping = TextWrapping.Wrap });
            row.Children.Add(new TextBlock { Text = $"{item.Inicio.LocalDateTime:HH:mm} – {item.Fim.LocalDateTime:HH:mm} · " + (item.AvisoMinutos < 0 ? "Sem lembrete" : $"Lembrete {item.AvisoMinutos} min antes"), Foreground = (Brush)FindResource("TextoNevoa"), Margin = new Thickness(0, 8, 0, 8) });
            row.Children.Add(new TextBlock { Text = item.Notas, Foreground = (Brush)FindResource("TextoGelo"), TextWrapping = TextWrapping.Wrap });
            var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; var edit = new Button { Content = "Editar", Margin = new Thickness(0, 0, 12, 0) }; edit.Click += (_, _) => Editar(item); actions.Children.Add(edit);
            var remove = new Button { Content = "Excluir" }; remove.Click += (_, _) => { if (MessageBox.Show($"Excluir {item.Titulo}?", "Agenda", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return; try { _agenda.Salvar(item with { Excluido = true }); Carregar(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }; actions.Children.Add(remove); row.Children.Add(actions);
            _items.Children.Add(new Border { Child = row, Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 12), Background = (Brush)FindResource("PainelVidroEscuroFundo"), CornerRadius = new CornerRadius(5) });
        }
    }
    private void DesenharCalendario(int direcao = 0)
    {
        _calendar.Children.Clear(); _calendar.RowDefinitions.Clear();
        _calendar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); _calendar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); _calendar.RowDefinitions.Add(new RowDefinition());
        var nav = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var previous = new Button { Content = "‹", ToolTip = "Mês anterior", FontSize = 21, Width = 40, Height = 40, Padding = new Thickness(0), IsEnabled = _month > new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) }; DockPanel.SetDock(previous, Dock.Left); previous.Click += (_, _) => { _month = _month.AddMonths(-1); DesenharCalendario(-1); }; nav.Children.Add(previous);
        var next = new Button { Content = "›", ToolTip = "Próximo mês", FontSize = 21, Width = 40, Height = 40, Padding = new Thickness(0) }; DockPanel.SetDock(next, Dock.Right); next.Click += (_, _) => { _month = _month.AddMonths(1); DesenharCalendario(1); }; nav.Children.Add(next);
        nav.Children.Add(new TextBlock { Text = _month.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("pt-BR")), Foreground = (Brush)FindResource("TextoGelo"), FontSize = 24, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center }); _calendar.Children.Add(nav);
        var weekdays = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7, Height = 32 };
        foreach (var name in new[] { "SEG", "TER", "QUA", "QUI", "SEX", "SÁB", "DOM" }) weekdays.Children.Add(new TextBlock { Text = name, FontSize = 11, Foreground = (Brush)FindResource("TextoNevoa"), TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetRow(weekdays, 1); _calendar.Children.Add(weekdays);
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7, Rows = 6 };
        var events = _agenda.Listar().Where(c => !c.Excluido).ToArray();
        var offset = ((int)_month.DayOfWeek + 6) % 7;
        for (var i = 0; i < 42; i++)
        {
            var date = _month.AddDays(i - offset);
            var valid = AgendaDatas.PodeSelecionar(date, DateTime.Today);
            var daily = events.Where(c => c.Inicio.LocalDateTime.Date <= date && c.Fim.LocalDateTime.Date >= date).ToArray();
            var selected = date == _day; var today = date == DateTime.Today;
            var content = new StackPanel(); content.Children.Add(new TextBlock { Text = date.Day.ToString(), FontSize = 18, FontWeight = selected || today ? FontWeights.Bold : FontWeights.Normal });
            if (daily.Length > 0) content.Children.Add(new TextBlock { Text = $"● {daily.Length}", FontSize = 11, Foreground = selected ? (Brush)FindResource("SobreAcento") : (Brush)Application.Current.Resources["AcaoCiano"], Margin = new Thickness(0, 5, 0, 0) });
            if (today || selected) content.Children.Add(new TextBlock { Text = selected ? "Selecionado" : "Hoje", FontSize = 9, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
            var button = new Button { Style = (Style)Application.Current.Resources["DiaAgenda"], Content = content, IsEnabled = valid, Opacity = valid ? 1 : .28, Padding = new Thickness(5), Margin = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Top, ToolTip = valid ? date.ToString("dd/MM/yyyy") + (daily.Length > 0 ? "\n" + string.Join("\n", daily.Select(c => c.Titulo)) : "") : "Esta data já passou", Background = selected ? (Brush)Application.Current.Resources["AcaoCiano"] : (Brush)Application.Current.Resources["PainelVidroEscuroFundo"], BorderBrush = today || selected ? (Brush)Application.Current.Resources["AcaoCiano"] : (Brush)Application.Current.Resources["BordaLinha"], BorderThickness = new Thickness(today || selected ? 2 : 1), Foreground = selected ? (Brush)FindResource("SobreAcento") : (Brush)Application.Current.Resources[date.Month == _month.Month ? "TextoGelo" : "TextoNevoa"] };
            button.Click += (_, _) => AbrirDia(date); grid.Children.Add(button);
        }
        Grid.SetRow(grid, 2); _calendar.Children.Add(grid);
        if (direcao != 0) Entrada(grid, direcao * 32);
    }
    private void Editar(Compromisso? item) => CriarEditor(item).ShowDialog();

    public Window CriarEditor(Compromisso? item)
    {
        var dataInicial = _quadro ? DateTime.Today : _day;
        var start = item?.Inicio.LocalDateTime ?? dataInicial.Date.AddHours(dataInicial == DateTime.Today ? DateTime.Now.Hour + 1 : 9);
        var end = item?.Fim.LocalDateTime ?? start.AddHours(1);
        var title = new TextBox { Text = item?.Titulo ?? "" }; var notes = new TextBox { Text = item?.Notas ?? "", AcceptsReturn = true, Height = 70, TextWrapping = TextWrapping.Wrap };
        var date = new DatePicker { Style = (Style)Application.Current.Resources["SeletorDataAgenda"], DisplayDateStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), SelectedDate = start.Date < DateTime.Today ? DateTime.Today : start.Date }; var until = new DatePicker { Style = (Style)Application.Current.Resources["SeletorDataAgenda"], DisplayDateStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), SelectedDate = end.Date < DateTime.Today ? DateTime.Today : end.Date }; var time = new TextBox { Text = start.ToString("HH:mm") }; var endTime = new TextBox { Text = end.ToString("HH:mm") };
        date.BlackoutDates.AddDatesInPast(); until.BlackoutDates.AddDatesInPast();
        var reminders = new[] { -1, 0, 5, 10, 15, 30, 60, 1440, item?.AvisoMinutos ?? 15 }.Distinct().OrderBy(m => m).ToArray(); var reminder = new ComboBox { ItemsSource = reminders.Select(m => m switch { -1 => "Sem lembrete", 0 => "No início", 1 => "1 minuto antes", 60 => "1 hora antes", 1440 => "1 dia antes", _ => $"{m} minutos antes" }).ToArray(), SelectedIndex = Array.IndexOf(reminders, item?.AvisoMinutos ?? 15) };
        var root = new DockPanel();
        var dialog = new Window
        {
            Title = item is null ? "Novo compromisso" : "Editar compromisso",
            Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            Width = Math.Min(540, SystemParameters.WorkArea.Width), Height = Math.Min(600, SystemParameters.WorkArea.Height),
            Content = new Border { Child = root, BorderThickness = new Thickness(1), BorderBrush = (Brush)FindResource("BordaLinha") }
        };
        dialog.SetResourceReference(BackgroundProperty, "FundoAbismo");
        var header = new DockPanel { Background = Brushes.Black, Height = 64 };
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        var fechar = new Button { Content = "×", FontSize = 22, Width = 38, Height = 38, Padding = new Thickness(0),
            Margin = new Thickness(12, 0, 16, 0), ToolTip = "Fechar", Foreground = Brushes.White, Background = Brushes.Black };
        System.Windows.Automation.AutomationProperties.SetName(fechar, "Fechar");
        fechar.Click += (_, _) => dialog.Close();
        DockPanel.SetDock(fechar, Dock.Right);
        header.Children.Add(fechar);
        var caption = new TextBlock { Text = dialog.Title, FontSize = 21, FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        var barra = new Border { Child = caption, Background = Brushes.Black, Padding = new Thickness(24, 0, 0, 0) };
        barra.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) dialog.DragMove(); };
        header.Children.Add(barra);

        var footer = new StackPanel { Margin = new Thickness(24, 8, 24, 20) };
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        status.SetResourceReference(TextBlock.ForegroundProperty, "AcaoCiano");
        footer.Children.Add(status);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancelar", IsCancel = true, Margin = new Thickness(0, 0, 10, 0) };
        var save = new Button { Content = "Salvar compromisso", IsDefault = true, Style = (Style)FindResource("BotaoPrimario") };
        actions.Children.Add(cancel);
        actions.Children.Add(save);
        footer.Children.Add(actions);

        var panel = new StackPanel { Margin = new Thickness(24, 4, 24, 0) };
        root.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        StackPanel Campo(string nome, Control controle)
        {
            var campo = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            var label = new TextBlock { Text = nome, FontSize = 13, Margin = new Thickness(0, 0, 0, 6) };
            label.SetResourceReference(TextBlock.ForegroundProperty, "TextoNevoa");
            System.Windows.Automation.AutomationProperties.SetName(controle, nome);
            campo.Children.Add(label);
            campo.Children.Add(controle);
            return campo;
        }
        void Periodo(string nome, DatePicker dia, TextBox hora)
        {
            var row = new Grid();
            row.ColumnDefinitions.Add(new());
            row.ColumnDefinitions.Add(new() { Width = new GridLength(144) });
            hora.MaxLength = 5;
            hora.Height = dia.Height = 46;
            hora.Padding = new Thickness(12, 6, 12, 6);
            var horario = Campo("Hora · HH:mm", hora);
            System.Windows.Automation.AutomationProperties.SetName(hora, nome + " em horas e minutos");
            horario.Margin = new Thickness(14, 12, 0, 0);
            Grid.SetColumn(horario, 1);
            row.Children.Add(Campo(nome, dia));
            row.Children.Add(horario);
            panel.Children.Add(row);
        }
        panel.Children.Add(Campo("Título", title));
        Periodo("Início", date, time);
        Periodo("Término", until, endTime);
        panel.Children.Add(Campo("Aviso no celular", reminder));
        panel.Children.Add(Campo("Notas", notes));
        dialog.ContentRendered += (_, _) => title.Focus();
        save.Click += (_, _) => { try { if (!TimeSpan.TryParseExact(time.Text, @"hh\:mm", null, out var h) || !TimeSpan.TryParseExact(endTime.Text, @"hh\:mm", null, out var eh) || date.SelectedDate is null || until.SelectedDate is null) throw new ArgumentException("Confira as datas e horários."); var value = new Compromisso(item?.Id ?? Guid.NewGuid().ToString(), title.Text, new DateTimeOffset(date.SelectedDate.Value.Date + h), new DateTimeOffset(until.SelectedDate.Value.Date + eh), reminders[Math.Max(0, reminder.SelectedIndex)], notes.Text, item?.Versao ?? 0, Etapa: item?.Etapa ?? EtapaCompromisso.Planejado); _agenda.Salvar(value); _day = value.Inicio.LocalDateTime.Date; _month = new DateTime(_day.Year, _day.Month, 1); dialog.Close(); Carregar(); } catch (Exception ex) { status.Text = ex.Message; } };
        return dialog;
    }
}
