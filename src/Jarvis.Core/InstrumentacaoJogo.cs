namespace Jarvis.Core;
public sealed record SensorJogo(string Nome, string Unidade, double? Valor);
public sealed record ControleVentoinha(string Id, string Nome, float Minimo, float Maximo);
public sealed record AmostraJogo(DateTimeOffset Instante, IReadOnlyList<SensorJogo> Sensores, IReadOnlyList<ControleVentoinha> Ventoinhas, string Hardware)
{
    public SensorJogo? Localizar(string nome)
    {
        var unidade = nome switch
        {
            "Temperatura CPU" or "Temperatura GPU" => "°C",
            "Clock GPU" => "MHz",
            "Potência GPU" => "W",
            "Ventoinha GPU" => "RPM",
            _ => null
        };
        if (unidade is null) return Sensores.FirstOrDefault(s => s.Nome == nome);
        var prefixo = nome.EndsWith("CPU", StringComparison.Ordinal) ? "CPU · " : "GPU · ";
        return Sensores.FirstOrDefault(s => s.Nome.StartsWith(prefixo, StringComparison.Ordinal) &&
            s.Unidade == unidade && s.Valor.HasValue);
    }
}
public interface IInstrumentacaoJogo : IDisposable
{
    Task<AmostraJogo> LerAsync(CancellationToken ct = default);
    Task DefinirVentoinhaAsync(string id, float? porcentagem);
    void Restaurar();
}
