using Jarvis.Ai;
using Jarvis.Core;

namespace Jarvis.Tests;

public sealed class SelecaoAplicativoTest
{
    [Fact]
    public void NomeExatoTemPreferenciaSobreSubstituicaoFonetica()
    {
        AppInfo[] apps = [new("code", "Visual Studio Code", "editor", false, false)];
        Assert.Equal("code", ResolverAplicativo.Encontrar(apps, "Visual Studio Code")?.Id);
    }

    [Fact]
    public void ApelidoComAcentoUsaAMesmaNormalizacaoDaFala()
    {
        AppInfo[] apps = [new("chrome", "Google Chrome", "navegador", false, false)];
        Assert.Equal("chrome", ResolverAplicativo.Encontrar(apps, "Crômio")?.Id);
    }

    [Fact]
    public void ApelidoDuplicadoNaoEscolheOPrimeiroAplicativo()
    {
        AppInfo[] apps = [new("a", "Editor A", "editor", false, false), new("b", "Editor B", "editor", false, false)];
        Assert.Null(ResolverAplicativo.Encontrar(apps, "editor", true));
    }
}
