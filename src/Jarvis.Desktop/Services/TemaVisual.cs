using System.Windows;
using System.Windows.Media;

namespace Jarvis.Desktop.Services;

public static class TemaVisual
{
    private static volatile Jarvis.Core.EstadoTema _tema = new("ultron", 0);
    public static Jarvis.Core.EstadoTema Estado => _tema;
    public static string Atual => _tema.Id;
    public static event EventHandler? Alterado;
    public static string Fundo => Atual == "jarvis" ? "#D5DEE9" : "#000000";
    public static string Acento => Atual == "jarvis" ? "#326DA8" : Jarvis.Core.Theme.CianoHolo;
    public static void Escolher(string id)
    {
        if (id is not ("ultron" or "jarvis")) return;
        if (Atual != id) _tema = new(id, _tema.Revisao + 1);
        AplicarRecursos();
        Alterado?.Invoke(null, EventArgs.Empty);
    }
    public static void AplicarRecursos()
    {
        if (Application.Current is not { } app) return;
        bool claro = Atual == "jarvis";
        var logo = new System.Windows.Media.Imaging.BitmapImage(
            new Uri($"pack://application:,,,/Jarvis.Desktop;component/Assets/Artwork/orbita_{Atual}.png"));
        logo.Freeze();
        app.Resources["LogoOrbita"] = logo;
        var colors = new Dictionary<string, string> {
            ["FundoAbismo"] = Fundo,
            ["PainelVidroEscuroFundo"] = claro ? "#E5EBF2" : "#101010",
            ["PainelVidroFundo"] = claro ? "#E5EBF2" : "#161516",
            ["BordaLinha"] = claro ? "#B4C2D2" : "#343235",
            ["TextoGelo"] = claro ? "#202E40" : "#FFFFFF",
            ["TextoNevoa"] = claro ? "#455A70" : "#B9B6BA",
            ["FundoStatus"] = claro ? "#CADDF2" : "#401A1A",
            ["TextoStatus"] = claro ? "#174D83" : "#FF9999",
            ["TextoPerigo"] = claro ? "#921E2B" : "#FF9797",
            ["FundoPerigo"] = claro ? "#F3DFE3" : "#341518",
            ["SobreAcento"] = claro ? "#FFFFFF" : "#000000", ["AcaoCiano"] = Acento, ["CorVerde"] = Acento
        };
        foreach (var (key, hex) in colors)
            app.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }
}
