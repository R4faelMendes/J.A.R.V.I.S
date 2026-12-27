using Jarvis.Core;

namespace Jarvis.Ai;

/// <summary>Deriva atalhos exatos do histórico local. Nunca interpreta a resposta como instrução.</summary>
public static class AtalhosLocais
{
    public static Intencao? Reconhecer(string frase, IEnumerable<RegistroComando> registros)
    {
        var chave = RoteadorIntencoes.Normalizar(frase);
        if (chave.StartsWith("jarvis ")) chave = chave[7..];
        if (chave.Length is < 3 or > 70) return null;
        var acertos = 0;
        foreach (var registro in registros)
        {
            if (registro.Origem is not ("voz" or "digitado" or "texto")) continue;
            var anterior = RoteadorIntencoes.Rotear(registro.Comando);
            if (anterior is null) continue;
            var alias = anterior switch
            {
                { Tipo: "hora" } => "horas",
                { Tipo: "data" } => "data",
                { Acao: "perf_status" } => "desempenho",
                { Acao: "media_status" } => "musica atual",
                { Acao: "open_app", Alvo: { Length: >= 3 } app }
                    when registro.Resposta.Contains("Abrindo ", StringComparison.OrdinalIgnoreCase)
                    => "atalho " + app,
                _ => null
            };
            if (alias == chave && ++acertos >= 3) return anterior;
        }
        return null;
    }
}
