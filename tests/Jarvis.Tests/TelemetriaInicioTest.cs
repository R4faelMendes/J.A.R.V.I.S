using Jarvis.Core;
using Jarvis.Desktop.Services;

namespace Jarvis.Tests;

public sealed class TelemetriaInicioTest
{
    private sealed class Monitor : IPerfMonitor
    {
        public int Sensores, LeiturasCpu;
        public double CpuPercent { get { LeiturasCpu++; return 24; } }
        public double MemoriaPercent => 40;
        public double GpuPercent { get { Sensores++; return 35; } }
        public double DiscoPercent { get { Sensores++; return 50; } }
        public double TemperaturaC { get { Sensores++; return 60; } }
        public double CpuPropria => 1;
        public IReadOnlyList<ProcessoInfo> TopProcessos() => [];
        public void EncerrarProcesso(int id) => throw new NotSupportedException();
    }

    [Fact]
    public async Task InicioNaoAcessaSensoresEConsultaCompletaReaproveitaCpu()
    {
        var monitor = new Monitor();
        using var servico = new TelemetriaService(() => monitor);
        var resumo = await servico.ObterResumoAsync();
        Assert.Equal(24d, resumo.Cpu);
        Assert.Null(resumo.Gpu);
        Assert.Equal(0, monitor.Sensores);
        var completa = await servico.ObterAsync();
        Assert.Equal(35d, completa.Gpu);
        Assert.Equal(60d, completa.Temperatura);
        Assert.Equal(50d, completa.Disco);
        Assert.Same(completa, await servico.ObterResumoAsync());
        Assert.Same(completa, await servico.ObterAsync());
        Assert.Equal(1, monitor.LeiturasCpu);
        Assert.Equal(3, monitor.Sensores);
    }
}
