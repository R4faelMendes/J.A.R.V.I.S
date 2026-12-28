using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Jarvis.Desktop.Renderers;
using SkiaSharp;
using Jarvis.Core;
using Jarvis.Desktop.Services;
using Jarvis.Desktop.ViewModels;

namespace Jarvis.Desktop.Views;

public sealed class MiniOverlay : Window
{
    private readonly Window _principal;
    private readonly ScaleTransform _pulso = new();
    private WindowState _anterior;
    private bool _fechado;

    // Uma janela com Owner seria ocultada pelo próprio Windows ao minimizar.
    public MiniOverlay(Window principal)
    {
        _principal = principal;
        _anterior = principal.WindowState;
        Title = "Mini reator Jarvis";
        Width = Height = 120;
        Topmost = true;
        ShowActivated = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Left = SystemParameters.WorkArea.Right - Width - 20;
        Top = SystemParameters.WorkArea.Bottom - Height - 20;
        var desenho = new Image { RenderTransformOrigin = new Point(.5, .5), RenderTransform = _pulso };
        RenderOptions.SetBitmapScalingMode(desenho, BitmapScalingMode.HighQuality);
        Content = desenho;
        void AtualizarArte(object? sender, EventArgs e)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.InvokeAsync(() => AtualizarArte(sender, e)); return; }
            if (IsVisible) desenho.Source = TemaVisual.Atual == "ultron" ? Vermelho.Value : Azul.Value;
        }
        IsVisibleChanged += (_, _) => AtualizarArte(null, EventArgs.Empty);
        TemaVisual.Alterado += AtualizarArte;
        Cursor = Cursors.Hand;
        ToolTip = "Arraste para mover · Clique duas vezes para abrir o Jarvis";
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) Restaurar();
            else if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        };
        var menu = new ContextMenu();
        var abrir = new MenuItem { Header = "Abrir Jarvis" };
        abrir.Click += (_, _) => Restaurar();
        var ocultar = new MenuItem { Header = "Ocultar até a próxima minimização" };
        ocultar.Click += (_, _) => Hide();
        menu.Items.Add(abrir);
        menu.Items.Add(ocultar);
        ContextMenu = menu;
        principal.StateChanged += MudouJanela;
        IsVisibleChanged += (_, _) => Animar();
        ConfiguracaoApp.ConfiguracoesAlteradas += Atualizar;
        ServicosAplicacao.Jogo.Alterado += Atualizar;
        var vm = principal.DataContext as MainViewModel;
        if (vm != null) vm.PropertyChanged += MudouEstado;
        Closed += (_, _) =>
        {
            _fechado = true;
            TemaVisual.Alterado -= AtualizarArte;
            principal.StateChanged -= MudouJanela;
            ConfiguracaoApp.ConfiguracoesAlteradas -= Atualizar;
            ServicosAplicacao.Jogo.Alterado -= Atualizar;
            if (vm != null) vm.PropertyChanged -= MudouEstado;
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.SystemKey == Key.F4 && Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
            {
                e.Handled = true;
                Hide();
            }
        };
    }

    private void MudouJanela(object? sender, EventArgs e)
    {
        if (_principal.WindowState == WindowState.Minimized) Show();
        else { _anterior = _principal.WindowState; Hide(); }
    }

    public void Restaurar()
    {
        Hide();
        _principal.Show();
        if (_principal.WindowState == WindowState.Minimized)
            _principal.WindowState = _anterior == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
        _principal.Activate();
    }

    private void MudouEstado(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.EstadoReator)) Atualizar(sender, e);
    }

    private void Atualizar(object? sender, EventArgs e) => Dispatcher.InvokeAsync(Animar);

    private void Animar()
    {
        DoubleAnimation? animacao = null;
        if (!_fechado && IsVisible && !ConfiguracaoApp.ReduzirAnimacoes &&
            !ConfiguracaoApp.ModoEconomico && !ServicosAplicacao.Jogo.Ativo)
        {
            var falando = (_principal.DataContext as MainViewModel)?.EstadoReator == ReactorState.Falando;
            animacao = new DoubleAnimation(.96, falando ? 1.07 : 1.01, TimeSpan.FromSeconds(falando ? .28 : 1.8))
            {
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Timeline.SetDesiredFrameRate(animacao, falando ? 15 : 8);
        }
        _pulso.BeginAnimation(ScaleTransform.ScaleXProperty, animacao);
        _pulso.BeginAnimation(ScaleTransform.ScaleYProperty, animacao);
    }

    // Reutiliza o desenho do início. Só a escala é animada, sem renderizar a esfera a cada quadro.
    private static readonly Lazy<BitmapSource> Azul = new(() => CriarMiniatura(false));
    private static readonly Lazy<BitmapSource> Vermelho = new(() => CriarMiniatura(true));

    private static BitmapSource CriarMiniatura(bool ultron)
    {
        const int lado = 360;
        using var bitmap = new SKBitmap(lado, lado, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Translate((lado - 516) / 2f, 0);
        EsferaDesktop.Desenhar(canvas, 516, lado, 1.2, 0, ultron);
        canvas.Flush();
        var imagem = BitmapSource.Create(lado, lado, 96, 96, PixelFormats.Pbgra32, null,
            bitmap.GetPixels(), bitmap.ByteCount, bitmap.RowBytes);
        imagem.Freeze();
        return imagem;
    }
}

/// <summary>Ícone da bandeja: Abrir, Silenciar, Sair (WPF nativo).</summary>
public sealed class TrayService : IDisposable
{
    private readonly Hardcodet.Wpf.TaskbarNotification.TaskbarIcon _icone;

    public event EventHandler? AoAbrir;
    public event EventHandler<bool>? AoSilenciar;

    public TrayService()
    {
        _icone = new Hardcodet.Wpf.TaskbarNotification.TaskbarIcon
        {
            ToolTipText = "Jarvis",
            IconSource = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Jarvis.Desktop;component/Assets/jarvis.ico")),
        };
        var menu = new ContextMenu();
        var abrir = new MenuItem { Header = "Abrir" };
        abrir.Click += (_, _) => AoAbrir?.Invoke(this, EventArgs.Empty);
        var mudo = new MenuItem { Header = "Silenciar", IsCheckable = true };
        mudo.Checked += (_, _) => AoSilenciar?.Invoke(this, true);
        mudo.Unchecked += (_, _) => AoSilenciar?.Invoke(this, false);
        var sair = new MenuItem { Header = "Sair" };
        sair.Click += (_, _) => Application.Current.Shutdown();
        menu.Items.Add(abrir);
        menu.Items.Add(mudo);
        menu.Items.Add(sair);
        _icone.ContextMenu = menu;
        _icone.TrayMouseDoubleClick += (_, _) => AoAbrir?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => _icone.Dispose();
}
