using Jarvis.Voice;
namespace Jarvis.Tests;

public sealed class PreparacaoVozTest
{
    [Fact]
    public void DiagnosticoUsaAMesmaVozReservaDoPiper()
    {
        var pasta = Directory.CreateTempSubdirectory("jarvis-tts-");
        try
        {
            var vozes = pasta.CreateSubdirectory("piper-voices");
            var modelo = Path.Combine(vozes.FullName, "pt_BR-faber-medium.onnx");
            using (var f = File.Create(modelo)) f.SetLength(1_000_001);
            File.WriteAllText(modelo + ".json", """{"audio":{},"phoneme_id_map":{"a":[1]}}""");
            using var piper = new PiperTts(pasta.FullName);
            var recurso = new PreparacaoVozService(pasta.FullName).Verificar().Last();
            Assert.True(recurso.Pronto);
            Assert.Equal(modelo, piper.ModeloAtual);
        }
        finally { pasta.Delete(true); }
    }

    [Fact]
    public async Task InstalacaoAusenteNaoAlegaVozProntaENaoIniciaBinarios()
    {
        var pasta = Path.Combine(Path.GetTempPath(), "jarvis-setup-test-" + Guid.NewGuid().ToString("N"));
        var setup = new PreparacaoVozService(pasta);
        Assert.Equal(4, setup.Verificar().Count);
        Assert.All(setup.Verificar(), item => Assert.False(item.Pronto));
        await Assert.ThrowsAsync<InvalidOperationException>(() => setup.TestarAsync(default));
        Assert.False(Directory.Exists(pasta));
    }
}
