namespace Jarvis.Core;

public sealed record ResultadoModoJogo(bool Ativo, string Mensagem);
public interface IModoJogo
{
    bool Ativo { get; }
    event EventHandler? Alterado;
    Task<ResultadoModoJogo> AtivarAsync();
    Task<ResultadoModoJogo> DesativarAsync();
}

public static class PerfilJogo
{
    public static int FpsTransmissao(int solicitado, bool ativo) => ativo ? Math.Min(10, solicitado) : solicitado;
}
