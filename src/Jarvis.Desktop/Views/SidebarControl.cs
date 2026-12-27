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
        foreach (var (page, label, icon) in new[] { (PageType.Nucleo, "Início", "home"), (PageType.Conversa, "Histórico de comandos", "message-square"), (PageType.ModoJogo, "Modo jogo", "game"), (PageType.Apps, "Aplicativos", "layout-grid"), (PageType.Desempenho, "Desempenho", "gauge"), (PageType.Emails, "E-mails", "mail"), (PageType.Agenda, "Agenda", "calendar-days"), (PageType.Celular, "Dispositivos", "smartphone"), (PageType.Configuracoes, "Configurações", "settings") })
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
            button.Background = active ? (Brush)FindResource("BordaLinha") : Brushes.Transparent;
            button.SetResourceReference(ForegroundProperty, active ? "AcaoCiano" : "TextoNevoa");
        }
    }
    protected override void OnKeyDown(KeyEventArgs e) { var keys = _items.Keys.ToArray(); var i = Array.IndexOf(keys, PaginaAtual); if (e.Key is Key.Down or Key.Up) { PaginaAtual = keys[Math.Clamp(i + (e.Key == Key.Down ? 1 : -1), 0, keys.Length - 1)]; Navegar?.Invoke(this, PaginaAtual); e.Handled = true; } base.OnKeyDown(e); }
}


