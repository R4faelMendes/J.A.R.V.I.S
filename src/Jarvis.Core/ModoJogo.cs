namespace Jarvis.Core;

public sealed record ResultadoModoJogo(bool Ativo, string Mensagem);
public interface IModoJogo
{
    bool Ativo { get; }
    event EventHandler? Alterado;
    Task<ResultadoModoJogo> AtivarAsync();
    Task<ResultadoModoJogo> DesativarAsync();
}
