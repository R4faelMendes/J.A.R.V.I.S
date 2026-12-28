using Jarvis.Core;
using Jarvis.Sistema;

namespace Jarvis.Tests;

public sealed class ModoJogoTest
{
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
