namespace Jarvis.Core;

public sealed record PaletaJarvis(string Id, string Nome, string Fundo, string Painel, string Linha, string Acento, string EnergiaSecundaria);
public sealed record EstadoTema(string Id, long Revisao);

public static class TemasJarvis
{
    private static readonly PaletaJarvis Ultron = new("ultron", "Ultron", Theme.Abismo, Theme.Vidro, Theme.Linha, Theme.VerdeSistema, Theme.Gelo);
    private static readonly PaletaJarvis JarvisClaro = new("jarvis", "Jarvis", "#D5DEE9", "#E5EBF2", "#B4C2D2", "#326DA8", "#202E40");
    public static IReadOnlyList<PaletaJarvis> Catalogo { get; } = Array.AsReadOnly(new[] { Ultron, JarvisClaro });
    public static PaletaJarvis Atual => Claro ? JarvisClaro : Ultron;
    public static bool Claro => Estado.Id == "jarvis";
    public static EstadoTema Estado { get; private set; } = new("ultron", 0);
    public static event EventHandler? Alterado;
    public static EstadoTema Escolher(string id) => Sincronizar(new(id, Estado.Revisao + 1));
    public static EstadoTema Sincronizar(EstadoTema estado)
    {
        var id = estado.Id switch
        {
            "jarvis" or "ultron" => estado.Id,
            "azul" or "ambar" or "violeta" or "esmeralda" or "prata" or "rubi" => "ultron",
            _ => throw new ArgumentException("Tema desconhecido.", nameof(estado))
        };
        var mudou = Estado.Id != id;
        Estado = estado with { Id = id };
        if (mudou) Alterado?.Invoke(null, EventArgs.Empty);
        return Estado;
    }
    public static uint Rgb(string hex) => Convert.ToUInt32(hex.TrimStart('#'), 16);
    // Toda árvore de controles é armazenada na paleta base para permitir a volta ao Ultron.
    public static uint CorBase(uint rgb) => rgb switch
    {
        0xD5DEE9 => 0x000000, 0xE5EBF2 => 0x101010, 0xB4C2D2 => 0x333333,
        0x326DA8 => 0xFF4545, 0x202E40 => 0xFFFFFF, 0x455A70 => 0xBBBBBB,
        0xCADDF2 => 0x331719, 0x921E2B => 0xFFCECA, _ => rgb
    };

    public static uint Colorir(uint rgb)
    {
        var cor = Normalizar(CorBase(rgb));
        if (!Claro) return cor;
        return cor switch
        {
            0x000000 => 0xD5DEE9, 0xFF4545 => 0x326DA8,
            0x331719 or 0x591818 => 0xCADDF2, 0xFFCECA => 0x921E2B,
            0xFFFFFF or 0xE3E6EA => 0x202E40,
            0x404044 => 0xB4C2D2, 0x151517 => 0xE5EBF2,
            _ when (cor >> 16) == (cor & 255) && (cor >> 8 & 255) == (cor & 255)
                => (cor & 255) switch { < 44 => 0xE5EBF2, < 96 => 0xB4C2D2, < 220 => 0x455A70, _ => 0x202E40 },
            _ => cor
        };
    }

    private static uint Normalizar(uint rgb)
    {
        if (rgb is 0x000000 or 0x101010 or 0x333333 or 0xFFFFFF or 0xBBBBBB or 0xFF4545) return rgb;
        var role = rgb switch {
            0x030D16 or 0x050D18 or 0x172431 => Theme.Abismo,
            0x081B29 or 0x081422 or 0x1D2D3C or 0x243747 or 0x0B202F or 0x0D3348 or 0x0F2E45 or 0x1B2A38 => Theme.Vidro,
            0x1B3A57 or 0x3B5263 => Theme.Linha,
            0x00D800 or 0x4FD6FF or 0x82E0E6 or 0x00D9CF or 0x4DE3A1 or 0x35F29A => Theme.VerdeSistema,
            0xE6F6FF or 0xEDF5F5 or 0xE0FFFF => Theme.Gelo,
            0x8FA9BF or 0xA5BBC7 or 0x7892A5 or 0x96AFBF or 0x778899 or 0x708090 => Theme.Nevoa,
            _ => null
        };
        if (role is not null) return Rgb(role);
        var r = (int)(rgb >> 16 & 255); var g = (int)(rgb >> 8 & 255); var b = (int)(rgb & 255);
        if (!(b > r + 3 && b >= g * .80 && g >= r * .95)) return rgb;
        if (b < 110) {
            var gray = Math.Clamp((r + g + b) / 3, 8, 64);
            return (uint)((gray << 16) | (gray << 8) | gray);
        }
        return (b - r) / (double)b < .40 ? Rgb(Theme.Gelo) : Rgb(Theme.VerdeSistema);
    }
}
