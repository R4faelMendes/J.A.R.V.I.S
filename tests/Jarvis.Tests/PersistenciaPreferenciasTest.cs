using Jarvis.Data;

namespace Jarvis.Tests;

public sealed class PersistenciaPreferenciasTest
{
    [Fact]
    public void FalhaDeGravacaoNaoAlteraEstadoEmMemoria()
    {
        var pasta = Directory.CreateTempSubdirectory();
        try
        {
            var caminho = Path.Combine(pasta.FullName, "memoria.json");
            var memoria = new MemoriaPreferencias(caminho) { Ativa = true };
            memoria.Salvar("Nome", "Ana");
            File.Move(caminho, caminho + ".original");
            Directory.CreateDirectory(caminho);
            var erro = Record.Exception(() => memoria.Limpar());
            Assert.True(erro is IOException or UnauthorizedAccessException, erro?.Message);
            Assert.Single(memoria.Listar());
            Assert.Empty(pasta.GetFiles("*.tmp"));
        }
        finally { pasta.Delete(true); }
    }

    [Fact]
    public void ArquivoSemValoresNaoAtivaMemoriaNemImpedeConsulta()
    {
        var pasta = Directory.CreateTempSubdirectory();
        try
        {
            var caminho = Path.Combine(pasta.FullName, "memoria.json");
            File.WriteAllText(caminho, """{"Ativa":true,"Valores":null}""");
            var memoria = new MemoriaPreferencias(caminho);
            Assert.False(memoria.Ativa);
            Assert.Empty(memoria.Listar());
        }
        finally { pasta.Delete(true); }
    }
}
