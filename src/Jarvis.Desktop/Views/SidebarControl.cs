using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Jarvis.Core;
using Jarvis.Desktop.Services;
namespace Jarvis.Desktop.Views;
public sealed class SidebarControl : UserControl
{
    public static readonly DependencyProperty PaginaAtualProperty = DependencyProperty.Register(nameof(PaginaAtual), typeof(PageType), typeof(SidebarControl), new PropertyMetadata(PageType.Nucleo, (d, _) => ((SidebarControl)d).Atualizar()));
    public PageType PaginaAtual { get => (PageType)GetValue(PaginaAtualProperty); set => SetValue(PaginaAtualProperty, value); }
    public event EventHandler<PageType>? Navegar;
    private readonly Dictionary<PageType, Button> _items = new();
    public SidebarControl()
    {
        var column = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (page, label, icon) in new[] { (PageType.Nucleo, "Início", "home"), (PageType.ModoJogo, "Modo jogo", "game"), (PageType.Apps, "Aplicativos", "layout-grid"), (PageType.Desempenho, "Desempenho", "gauge"), (PageType.Emails, "E-mails", "mail"), (PageType.Agenda, "Agenda", "quadro"), (PageType.Calendario, "Calendário", "calendar-days"), (PageType.Celular, "Dispositivos", "smartphone"), (PageType.Configuracoes, "Configurações", "settings") })
        {
            var button = new Button
            {
                Content = Icones.Criar(icon, 21), HorizontalContentAlignment = HorizontalAlignment.Center,
                Width = 46, Height = 46, Padding = new Thickness(0), Margin = new Thickness(0, 3, 0, 3),
                BorderThickness = new Thickness(0), ToolTip = label
            };
            button.Click += (_, _) => { PaginaAtual = page; Navegar?.Invoke(this, page); }; AutomationProperties.SetName(button, label); _items.Add(page, button); column.Children.Add(button);
        }
        Content = new ScrollViewer { Content = column, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Loaded += (_, _) => TemaVisual.Alterado += AoMudarTema;
        Unloaded += (_, _) => TemaVisual.Alterado -= AoMudarTema;
        Atualizar();
    }
    private void AoMudarTema(object? sender, EventArgs e) => Atualizar();
    private void Atualizar()
    {
        foreach (var (page, button) in _items)
        {
            var active = page == PaginaAtual;
            if (active) button.SetResourceReference(BackgroundProperty, "BordaLinha");
            else button.Background = Brushes.Transparent;
            button.SetResourceReference(ForegroundProperty, active ? "AcaoCiano" : "TextoNevoa");
        }
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Up)
        {
            var keys = _items.Keys.ToArray();
            var i = Array.FindIndex(keys, key => _items[key].IsKeyboardFocusWithin);
            if (i < 0) i = Array.IndexOf(keys, PaginaAtual);
            PaginaAtual = keys[Math.Clamp(i + (e.Key == Key.Down ? 1 : -1), 0, keys.Length - 1)];
            _items[PaginaAtual].Focus();
            Navegar?.Invoke(this, PaginaAtual);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }
}


