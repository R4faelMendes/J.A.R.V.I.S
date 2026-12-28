using Jarvis.Core;
namespace Jarvis.Sistema;

/// <summary>O modo de jogo coordena o HUD, a renderização e o limite de transmissão.</summary>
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
            ? "Modo jogo ativado."
            : "Modo jogo desativado."));
    }
}
