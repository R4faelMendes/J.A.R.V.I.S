using System.Windows;
using System.Windows.Controls;
using Jarvis.Core;
namespace Jarvis.Desktop.Views.Pages;

public sealed class ConfiguracoesPage : PaginaBase
{
    public ConfiguracoesPage() : base("", "Configurações") { }
    protected override void Montar(Grid container)
    {
        var tabs = new TabControl();
        container.Children.Add(tabs);
        StackPanel Tab(string title) {
            var panel = new StackPanel { Margin = new Thickness(16) };
            tabs.Items.Add(new TabItem { Header = title, Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
            return panel;
        }
        void Toggle(StackPanel panel, string name, bool value, Action<bool> set) {
            var check = new CheckBox { Content = name, IsChecked = value, Margin = new Thickness(0, 10, 0, 10) };
            check.Click += (_, _) => { set(check.IsChecked == true); ConfiguracaoApp.NotificarAlteracao(); };
            panel.Children.Add(check);
        }
        void Link(StackPanel panel, string name, PageType page) {
            var button = new Button { Content = name, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 5, 0, 5) };
            button.Click += (_, _) => Navegar(page); panel.Children.Add(button);
        }
        var general = Tab("Geral");
        var name = new TextBox { Text = ConfiguracaoApp.NomeUsuario, MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220 };
        general.Children.Add(new TextBlock { Text = "Nome", Margin = new Thickness(0, 0, 0, 6) }); general.Children.Add(name);
        var save = new Button { Content = "Salvar nome", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 12) };
        save.Click += (_, _) => { var n = name.Text.Trim(); if (n.Length == 0) return; ConfiguracaoApp.NomeUsuario = n; ConfiguracaoApp.IniciaisUsuario = n.Length > 1 ? n[..2].ToUpperInvariant() : n.ToUpperInvariant(); ConfiguracaoApp.NotificarAlteracao(); MostrarToast("Nome salvo."); };
        general.Children.Add(save);
        general.Children.Add(new TextBlock { Text = "Tema", Margin = new Thickness(0, 10, 0, 6) });
        var tema = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
        tema.Items.Add(new ComboBoxItem { Content = "Ultron", Tag = "ultron" });
        tema.Items.Add(new ComboBoxItem { Content = "Jarvis", Tag = "jarvis" });
        tema.SelectedIndex = Jarvis.Desktop.Services.TemaVisual.Atual == "jarvis" ? 1 : 0;
        tema.SelectionChanged += (_, _) => { if (tema.SelectedItem is ComboBoxItem item) Jarvis.Desktop.Services.TemaVisual.Escolher((string)item.Tag); };
        general.Children.Add(tema);
        Toggle(general, "Iniciar com Windows", ConfiguracaoApp.IniciarComWindows, ConfiguracaoApp.ConfigurarInicializacaoAutomatica);
        Toggle(general, "Reduzir animações", ConfiguracaoApp.ReduzirAnimacoes, v => ConfiguracaoApp.ReduzirAnimacoes = v);
        Toggle(general, "Modo econômico", ConfiguracaoApp.ModoEconomico, v => ConfiguracaoApp.ModoEconomico = v);
        var voice = Tab("Voz");
        voice.Children.Add(new TextBlock { Text = "Voz de saída", Margin = new Thickness(0, 0, 0, 8) });
        var voices = new ComboBox { MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 220 };
        foreach (var (label, file) in new[] { ("Faber", "pt_BR-faber-medium.onnx"), ("Cadu", "pt_BR-cadu-medium.onnx"), ("Edresson", "pt_BR-edresson-low.onnx") })
            voices.Items.Add(new ComboBoxItem { Content = label, Tag = file, IsSelected = ConfiguracaoApp.ModeloVoz == file });
        voices.SelectionChanged += (_, _) => { if (voices.SelectedItem is ComboBoxItem item) { ConfiguracaoApp.ModeloVoz = (string)item.Tag; ConfiguracaoApp.NotificarAlteracao(); } };
        voice.Children.Add(voices);
        var speed = new Slider { Minimum = .7, Maximum = 1.3, Value = ConfiguracaoApp.VelocidadeVoz, Width = 260, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 12) };
        speed.ValueChanged += (_, _) => { ConfiguracaoApp.VelocidadeVoz = speed.Value; ConfiguracaoApp.NotificarAlteracao(); };
        voice.Children.Add(new TextBlock { Text = "Velocidade" }); voice.Children.Add(speed);
        var test = new Button { Content = "Testar voz", HorizontalAlignment = HorizontalAlignment.Left };
        test.Click += (_, _) => Falar("Teste de voz do Jarvis."); voice.Children.Add(test);
        Link(voice, "Recursos de voz", PageType.PreparacaoVoz);
        var system = Tab("Sistema");
        Link(system, "Atualizações", PageType.Atualizacoes);
        Link(system, "Diagnóstico", PageType.Diagnostico);
    }
}
