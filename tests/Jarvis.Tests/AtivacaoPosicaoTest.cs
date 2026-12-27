using Jarvis.Voice;

namespace Jarvis.Tests;

public sealed class AtivacaoPosicaoTest
{
    [Theory]
    [InlineData("não pedi ao jarvis abrir calculadora")]
    [InlineData("como funciona o jarvis")]
    public void MencaoNoMeioNaoDescartaInicioDaFrase(string fala)
    {
        Assert.False(WakeWordMatcher.AtivacaoNoInicio(fala, "Jarvis"));
        Assert.Equal(fala, WakeWordMatcher.StripWakeWord(fala, "Jarvis"));
    }

    [Theory]
    [InlineData("Ei Jarvis, abrir calculadora", "ei jarvis")]
    [InlineData("Oi, Jarvi, abrir calculadora", "Jarvis")]
    [InlineData("Jarvis! Abrir calculadora", "Jarvis")]
    public void MantemComandoAposSaudacaoOuNomeComposto(string fala, string ativacao)
    {
        Assert.True(WakeWordMatcher.AtivacaoNoInicio(fala, ativacao));
        Assert.Equal("abrir calculadora", WakeWordMatcher.StripWakeWord(fala, ativacao));
    }
}
