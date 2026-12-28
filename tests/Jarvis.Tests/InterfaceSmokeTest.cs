using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using Jarvis.Core;
using Jarvis.Desktop.Services;
using Jarvis.Desktop.Views.Pages;

namespace Jarvis.Tests;

// Application.Shutdown impede que novas janelas WPF sejam exibidas neste processo.
// O xUnit executa coleções sem paralelismo depois das coleções comuns.
[CollectionDefinition("Aplicação WPF", DisableParallelization = true)]
public sealed class AplicacaoWpfCollection { }

[Collection("Aplicação WPF")]
public sealed class InterfaceSmokeTest
{
    private static void VerificarMiniReator(string output, string theme)
    {
        var host = new Window { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000 };
        var mini = new Jarvis.Desktop.Views.MiniOverlay(host) { Left = -5000, Top = -5000 };
        try
        {
            host.Show();
            Assert.False(mini.IsVisible);
            host.WindowState = WindowState.Minimized;
            Assert.True(mini.IsVisible);
            Assert.Null(mini.Owner);
            mini.UpdateLayout();
            Assert.NotNull(Assert.IsType<Image>(mini.Content).Source);
            var bmp = new RenderTargetBitmap((int)mini.Width, (int)mini.Height, 96, 96, PixelFormats.Pbgra32);
            bmp.Render((FrameworkElement)mini.Content);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var stream = File.Create(Path.Combine(output, theme + "-Mini.png"));
            png.Save(stream);
            mini.Restaurar();
            Assert.False(mini.IsVisible);
            Assert.Equal(WindowState.Normal, host.WindowState);
            host.WindowState = WindowState.Minimized;
            host.Hide();
            Assert.True(mini.IsVisible);
            mini.Restaurar();
            Assert.True(host.IsVisible);
            Assert.False(mini.IsVisible);
        }
        finally { mini.Close(); host.Close(); }
    }

    [Fact]
    public void Paginas_E_Temas_Usam_Recursos_Validos()
    {
        Exception? failure = null;
        var thread = new Thread(() => {
            try {
                var root = new DirectoryInfo(AppContext.BaseDirectory);
                while (root is not null && !File.Exists(Path.Combine(root.FullName, "Jarvis.sln"))) root = root.Parent;
                var doc = System.Xml.Linq.XDocument.Load(Path.Combine(root!.FullName, "src", "Jarvis.Desktop", "App.xaml"));
                System.Xml.Linq.XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
                var resources = doc.Root!.Element(ns + "Application.Resources")!.Elements().Single();
                resources.SetAttributeValue(System.Xml.Linq.XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml");
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(resources.ToString());
                var previous = TemaVisual.Atual;
                try {
                    var output = Path.Combine(root.FullName, "artifacts", "preview");
                    Directory.CreateDirectory(output);
                    foreach (var theme in new[] { "ultron", "jarvis" }) {
                        TemaVisual.Escolher(theme);
                        VerificarMiniReator(output, theme);
                        foreach (var type in new[] { PageType.Nucleo, PageType.Apps, PageType.Desempenho, PageType.Emails, PageType.Agenda, PageType.Calendario, PageType.Celular, PageType.ModoJogo, PageType.Configuracoes, PageType.Diagnostico, PageType.PreparacaoVoz, PageType.Atualizacoes }) {
                            var page = FabricaPaginas.Criar(type);
                            if (type == PageType.Nucleo)
                            {
                                var vm = new Jarvis.Desktop.ViewModels.MainViewModel();
                                var itens = Enumerable.Range(0, 6).Select(i => new EmailResumo(i.ToString(),
                                    $"{new[] { "Marina Costa", "Estúdio Norte", "Equipe de produto" }[i % 3]} <teste@example.org>",
                                    new[] { "Reunião confirmada para amanhã", "Novas opções para a identidade visual", "Resumo da semana e próximos passos" }[i % 3],
                                    "Conteúdo privado", DateTimeOffset.Now.AddHours(-i), i % 2 == 0)).Reverse().ToArray();
                                vm.MostrarResposta("Narração", new CaixaEntrada(itens, 1250, 32));
                                Assert.Equal(5, vm.ResumoEmails!.Mensagens.Count);
                                Assert.Equal("Marina Costa", ResumoCaixaEntrada.NomeRemetente(vm.ResumoEmails.Mensagens[0].Remetente));
                                Assert.All(vm.ResumoEmails.Mensagens, m => Assert.Empty(m.Previa));
                                page.DataContext = vm;
                            }
                            var host = new Border { Width = 1180, Height = 680, Background = (Brush)app.Resources["FundoAbismo"], Child = page };
                            host.Measure(new Size(1180, 680)); host.Arrange(new Rect(0, 0, 1180, 680)); host.UpdateLayout();
                            TemaDesktop.Aplicar(host);
                            Assert.True(page.DesiredSize.Width > 0);
                            if (type == PageType.Nucleo)
                            {
                                static IEnumerable<string> Linhas(DependencyObject item)
                                {
                                    if (item is TextBlock t) yield return t.Text;
                                    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(item); i++)
                                        foreach (var linha in Linhas(VisualTreeHelper.GetChild(item, i))) yield return linha;
                                }
                                var linhas = Linhas(host).ToArray();
                                Assert.Contains("E-mails recentes", linhas);
                                Assert.Single(linhas, t => t == "Marina Costa");
                                Assert.Single(linhas, t => t == "Estúdio Norte");
                                Assert.Contains("Equipe de produto", linhas);
                                Assert.DoesNotContain("Narração", linhas);
                                static IEnumerable<Button> Botoes(DependencyObject item)
                                {
                                    if (item is Button b) yield return b;
                                    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(item); i++)
                                        foreach (var filho in Botoes(VisualTreeHelper.GetChild(item, i))) yield return filho;
                                }
                                var inicio = Assert.IsType<NucleoPage>(page);
                                var destino = new EmailsPage();
                                inicio.AbrirEmail += destino.AbrirMensagem;
                                var caixa = ((Jarvis.Desktop.ViewModels.MainViewModel)page.DataContext).ResumoEmails!;
                                var botoes = Botoes(host).Where(b => System.Windows.Automation.AutomationProperties.GetName(b)
                                    .StartsWith("Abrir e-mail de ")).ToArray();
                                Assert.Equal(3, botoes.Length);
                                botoes[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                destino.ExibirCaixa(caixa with { Mensagens = caixa.Mensagens.Reverse().ToArray() });
                                Assert.Equal("1", destino.MensagemSelecionada?.Id);
                                destino.ExibirCaixa(caixa);
                                Assert.Equal("1", destino.MensagemSelecionada?.Id);
                                botoes[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Assert.Equal("2", destino.MensagemSelecionada?.Id);
                                destino.ExibirCaixa(caixa with { Mensagens = caixa.Mensagens.Take(2).ToArray() });
                                Assert.Null(destino.MensagemSelecionada);
                            }
                            if (type == PageType.Agenda && page is AgendaPage agenda)
                            {
                                var editor = agenda.CriarEditor(null);
                                Assert.Equal(WindowStyle.None, editor.WindowStyle);
                                var layout = (Border)editor.Content;
                                var size = new Size(540, 600);
                                layout.Measure(size);
                                layout.Arrange(new Rect(size));
                                layout.UpdateLayout();
                                var dock = (DockPanel)layout.Child;
                                Assert.Equal(Brushes.Black, ((DockPanel)dock.Children[0]).Background);
                                Assert.Equal(0d, ((ScrollViewer)dock.Children[2]).ScrollableHeight);
                                var preview = new RenderTargetBitmap(540, 600, 96, 96, PixelFormats.Pbgra32);
                                preview.Render(layout);
                                var encoder = new PngBitmapEncoder();
                                encoder.Frames.Add(BitmapFrame.Create(preview));
                                using var stream = File.Create(Path.Combine(output, theme + "-Editor.png"));
                                encoder.Save(stream);
                                editor.Close();
                            }
                            if (type == PageType.Configuracoes || type == PageType.Nucleo || type == PageType.Celular || type == PageType.Apps || type == PageType.Emails) {
                                var bmp = new RenderTargetBitmap(1180, 680, 96, 96, PixelFormats.Pbgra32);
                                bmp.Render(host); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
                                using var file = File.Create(Path.Combine(output, theme + "-" + type + ".png")); png.Save(file);
                            }
                        }
                    }
                    Assert.Equal("#326DA8", TemaVisual.Acento);
                    Assert.Equal(Color.FromRgb(213, 222, 233), ((SolidColorBrush)app.Resources["FundoAbismo"]).Color);
                } finally { TemaVisual.Escolher(previous); app.Shutdown(); }
            } catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(45)));
        Assert.Null(failure);
    }
}
