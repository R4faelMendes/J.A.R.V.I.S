using Jarvis.Core;
namespace Jarvis.Desktop.Services;

public sealed class TelemetriaService : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Func<IPerfMonitor> _criar;
    private IPerfMonitor? _monitor;
    private TelemetriaPc? _cache;
    private bool _completa;

    public TelemetriaService() : this(ServicosAplicacao.CriarMonitor) { }
    public TelemetriaService(Func<IPerfMonitor> criar) => _criar = criar;

    public Task<TelemetriaPc> ObterAsync() => LerAsync(completa: true);
    public Task<TelemetriaPc> ObterResumoAsync() => LerAsync(completa: false);

    private async Task<TelemetriaPc> LerAsync(bool completa)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var validade = TimeSpan.FromSeconds(ConfiguracaoApp.ModoEconomico ? 5 : 1);
            var recente = _cache is not null && DateTimeOffset.UtcNow - _cache.Instante < validade;
            if (recente && (!completa || _completa)) return _cache!;

            // A tela inicial só precisa de CPU e RAM. Uma consulta remota pode
            // completar a mesma amostra sem avançar o contador de CPU duas vezes.
            var dados = await Task.Run(() =>
            {
                var monitor = _monitor ??= _criar();
                var resumo = recente ? _cache! : Resumo(monitor);
                if (!completa) return resumo;
                var temperatura = monitor.TemperaturaC;
                return resumo with
                {
                    Gpu = Validar(monitor.GpuPercent),
                    Disco = Validar(monitor.DiscoPercent),
                    Temperatura = temperatura > 0 ? Validar(temperatura) : null
                };
            }).ConfigureAwait(false);
            _completa = completa;
            return _cache = dados;
        }
        finally { _gate.Release(); }
    }

    private static double? Validar(double valor) => double.IsFinite(valor) && valor >= 0 ? valor : null;
    private static TelemetriaPc Resumo(IPerfMonitor monitor)
    {
        var ram = Jarvis.Sistema.MemoriaWindows.Ler();
        return new(Validar(monitor.CpuPercent), ram?.Percentual ?? Validar(monitor.MemoriaPercent),
            null, null, null, DateTimeOffset.UtcNow, ram?.UsadaBytes, ram?.TotalBytes);
    }

    public void Dispose() => (_monitor as IDisposable)?.Dispose();
}
