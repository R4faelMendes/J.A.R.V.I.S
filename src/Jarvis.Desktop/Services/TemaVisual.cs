using System.Windows;
using System.Windows.Media;

namespace Jarvis.Desktop.Services;

public static class TemaVisual
{
    public static string Atual { get; private set; } = "ultron";
    public static event EventHandler? Alterado;
    public static string Acento => Atual == "jarvis" ? "#326DA8" : Jarvis.Core.Theme.CianoHolo;
    public static void Escolher(string id)
    {
        if (id is not ("ultron" or "jarvis")) return;
        Atual = id;
        AplicarRecursos();
        Alterado?.Invoke(null, EventArgs.Empty);
    }
    public static void AplicarRecursos()
    {
        if (Application.Current is not { } app) return;
        bool claro = Atual == "jarvis";
        var colors = new Dictionary<string, string> {
            ["FundoAbismo"] = claro ? "#E8EDF3" : "#000000",
            ["PainelVidroEscuroFundo"] = claro ? "#F3F6FA" : "#101010",
            ["PainelVidroFundo"] = claro ? "#F3F6FA" : "#161516",
            ["BordaLinha"] = claro ? "#CAD4E0" : "#343235",
            ["TextoGelo"] = claro ? "#202E40" : "#FFFFFF",
            ["TextoNevoa"] = claro ? "#52657A" : "#B9B6BA",
            ["TextoPerigo"] = claro ? "#921E2B" : "#FF9797",
            ["FundoPerigo"] = claro ? "#FFEBED" : "#341518",
            ["SobreAcento"] = claro ? "#FFFFFF" : "#000000", ["AcaoCiano"] = Acento, ["CorVerde"] = Acento
        };
        foreach (var (key, hex) in colors)
            app.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }
}
