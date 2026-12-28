using Jarvis.Core;
namespace Jarvis.Sistema;

/// <summary>O modo de jogo controla apenas a visibilidade do monitor de desempenho.</summary>
public sealed class ModoJogoService : IModoJogo
{
    private int _ativo;
    public bool Ativo => Volatile.Read(ref _ativo) != 0;
    public event EventHandler? Alterado;

    public Task<ResultadoModoJogo> AtivarAsync() => Definir(true);
    public Task<ResultadoModoJogo> DesativarAsync() => Definir(false);

    private Task<ResultadoModoJogo> Definir(bool ativo)
    {
        var valor = ativo ? 1 : 0;
        if (Interlocked.Exchange(ref _ativo, valor) != valor)
            Alterado?.Invoke(this, EventArgs.Empty);
        return Task.FromResult(new ResultadoModoJogo(ativo, ativo
            ? "Monitor de desempenho aberto."
            : "Monitor de desempenho fechado."));
    }
}
