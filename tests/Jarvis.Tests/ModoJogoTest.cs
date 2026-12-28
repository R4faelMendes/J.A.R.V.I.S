using Jarvis.Core;
using Jarvis.Sistema;

namespace Jarvis.Tests;

public sealed class ModoJogoTest
{
    [Theory]
    [InlineData(60, 10)]
    [InlineData(30, 10)]
    [InlineData(5, 5)]
    public async Task TransmissaoRecuperaTaxaAoSairDoJogo(int solicitado, int limite)
    {
        var jogo = new ModoJogoService();
        await jogo.AtivarAsync();
        Assert.Equal(limite, PerfilJogo.FpsTransmissao(solicitado, jogo.Ativo));
        await jogo.DesativarAsync();
        Assert.Equal(solicitado, PerfilJogo.FpsTransmissao(solicitado, jogo.Ativo));
    }

    [Fact]
    public void HudUsaSomenteLeiturasDoDispositivoCorreto()
    {
        var amostra = new AmostraJogo(DateTimeOffset.Now, [
            new("CPU · Pacote", "°C", 47),
            new("GPU · Núcleo", "°C", null),
            new("GPU · Sensor", "°C", 61),
            new("GPU · Potência", "W", 83)
        ], [], "Teste");
        Assert.Equal(47d, amostra.Localizar("Temperatura CPU")?.Valor);
        Assert.Equal(61d, amostra.Localizar("Temperatura GPU")?.Valor);
        Assert.Equal(83d, amostra.Localizar("Potência GPU")?.Valor);
        Assert.Null(amostra.Localizar("Clock GPU"));
    }

    [Fact]
    public async Task MonitorNaoMudaEconomiaAnimacoesNemSilenciaVoz()
    {
        var jogo = new ModoJogoService();
        var alteracoes = new List<bool>();
        jogo.Alterado += (_, _) => alteracoes.Add(jogo.Ativo);
        static (bool, bool, bool) Preferencias() =>
            (ConfiguracaoApp.ModoEconomico, ConfiguracaoApp.ReduzirAnimacoes, ConfiguracaoApp.ModoDiscretoAtivo);
        var antes = Preferencias();
        Assert.True((await jogo.AtivarAsync()).Ativo);
        Assert.Equal(antes, Preferencias());
        await jogo.AtivarAsync();
        Assert.False((await jogo.DesativarAsync()).Ativo);
        await jogo.DesativarAsync();
        Assert.Equal(new[] { true, false }, alteracoes);
        Assert.Equal(antes, Preferencias());
    }
}
