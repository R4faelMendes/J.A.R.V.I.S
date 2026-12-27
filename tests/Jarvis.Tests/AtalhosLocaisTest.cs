using Jarvis.Ai;
using Jarvis.Core;

namespace Jarvis.Tests;

public sealed class AtalhosLocaisTest
{
    private static RegistroComando[] Historico(string frase, string resposta, string origem = "voz") =>
        Enumerable.Range(1, 3).Select(i => new RegistroComando(i, "", frase, resposta, origem)).ToArray();

    [Fact]
    public void ReconheceSeparacaoDoNomePeloWhisperSomenteNoInicio()
    {
        const string frase = "E Arvis, abrir a calculadora.";
        Assert.True(Jarvis.Voice.WakeWordMatcher.AtivacaoNoInicio(frase, "Jarvis"));
        Assert.Equal("abrir a calculadora", Jarvis.Voice.WakeWordMatcher.StripWakeWord(frase, "Jarvis"));
        Assert.False(Jarvis.Voice.WakeWordMatcher.AtivacaoNoInicio("Falei com E Arvis", "Jarvis"));
    }

    [Fact]
    public void AprendeSomenteComRepeticaoEConsultaHoraAtual()
    {
        var registros = Historico("que horas são", "resposta antiga");
        Assert.Null(AtalhosLocais.Reconhecer("horas", registros.Take(2)));
        var hora = AtalhosLocais.Reconhecer("Jarvis, horas", registros);
        Assert.Equal("hora", hora?.Tipo);
        Assert.NotEqual("resposta antiga", hora?.Resposta);
    }

    [Fact]
    public void AplicativoExigeAtalhoExplicitoESucesso()
    {
        var registros = Historico("abrir calculadora", "Abrindo Calculadora.");
        Assert.Equal("calculadora", AtalhosLocais.Reconhecer("atalho calculadora", registros)?.Alvo);
        Assert.Null(AtalhosLocais.Reconhecer("calculadora", registros));
        Assert.Null(AtalhosLocais.Reconhecer("atalho calculadora", Historico("abrir calculadora", "Bloqueado")));
        Assert.Null(AtalhosLocais.Reconhecer("atalho calculadora", Historico("fechar calculadora", "Abrindo Calculadora.")));
        Assert.Null(AtalhosLocais.Reconhecer("data", Historico("que dia é hoje", "", "rotina")));
    }
}
