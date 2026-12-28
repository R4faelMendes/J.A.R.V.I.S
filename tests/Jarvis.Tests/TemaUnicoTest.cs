using Jarvis.Core;
namespace Jarvis.Tests;

public sealed class TemaUnicoTest
{
    [Fact]
    public void UltronTemContrasteEMapeamentoIdempotente()
    {
        TemasJarvis.Escolher("ultron");
        var paleta = TemasJarvis.Atual;
        Assert.Equal("#000000", paleta.Fundo);
        Assert.Equal("#FF4545", paleta.Acento);
        Assert.Equal("#FFFFFF", Theme.Gelo);
        foreach (var rgb in new uint[] { 0x00D800, 0x4FD6FF, 0x82E0E6, 0x00D9CF, 0x35F29A })
            Assert.Equal(0xFF4545u, TemasJarvis.Colorir(rgb));
        foreach (var rgb in new uint[] { 0x000000, 0x101010, 0x333333, 0xFFFFFF, 0xFF4545, 0x102235, 0x8FA9BF, 0xFF4D3D }) {
            var mapped = TemasJarvis.Colorir(rgb);
            Assert.Equal(mapped, TemasJarvis.Colorir(mapped));
        }
        // Vermelho e branco superam 4,5:1 sobre o painel; texto no botão vermelho deve ser preto.
        double Lum(uint rgb) {
            double F(uint n) { var v = n / 255d; return v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); }
            return .2126 * F(rgb >> 16 & 255) + .7152 * F(rgb >> 8 & 255) + .0722 * F(rgb & 255);
        }
        Assert.True((Lum(0xFF4545) + .05) / (Lum(0x101010) + .05) > 4.5);
        Assert.True((Lum(0xFF4545) + .05) / .05 > 4.5);
    }

    [Fact]
    public void TrocaDoPcNotificaUmaVezPorMudancaDePaleta()
    {
        var anterior = TemasJarvis.Estado;
        int eventos = 0;
        void Contar(object? sender, EventArgs e) => eventos++;
        TemasJarvis.Escolher("ultron");
        TemasJarvis.Alterado += Contar;
        try
        {
            TemasJarvis.Sincronizar(new("jarvis", 2));
            TemasJarvis.Sincronizar(new("jarvis", 3));
            Assert.Equal(1, eventos);
            Assert.Equal(3L, TemasJarvis.Estado.Revisao);
            Assert.Equal(0xD5DEE9u, TemasJarvis.Colorir(0));
            Assert.Equal(0x326DA8u, TemasJarvis.Colorir(0xFF4545));
            Assert.Equal(0x202E40u, TemasJarvis.Colorir(0xFFFFFF));
            TemasJarvis.Sincronizar(new("ultron", 4));
            Assert.Equal(2, eventos);
            Assert.Equal(0xFF4545u, TemasJarvis.Colorir(0x326DA8));
        }
        finally
        {
            TemasJarvis.Alterado -= Contar;
            TemasJarvis.Sincronizar(anterior);
        }
    }

    [Theory]
    [InlineData("azul")][InlineData("ambar")][InlineData("violeta")]
    [InlineData("esmeralda")][InlineData("prata")][InlineData("rubi")]
    public void ClienteAntigoNaoReativaPaletaRemovida(string id)
    {
        Assert.Equal("ultron", TemasJarvis.Sincronizar(new(id, 100)).Id);
        Assert.Equal("ultron", TemasJarvis.Escolher(id).Id);
        Assert.Equal(new[] { "ultron", "jarvis" }, TemasJarvis.Catalogo.Select(p => p.Id));
    }
}
