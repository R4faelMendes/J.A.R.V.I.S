using Jarvis.Core;
using Jarvis.Desktop.Services;

namespace Jarvis.Tests;

public sealed class EstadoEscutaTest
{
    [Fact]
    public void AtalhoNaoIndicaEscutaSemMicrofone()
    {
        using var motor = new MotorVoz(Path.GetTempPath());
        var estado = ReactorState.Ouvindo;
        motor.EstadoMudou += (_, valor) => estado = valor;
        motor.AtivarEscutaPorTecla();
        Assert.Equal(ReactorState.Repouso, estado);
    }

    [Fact]
    public async Task EscutaSilenciadaContinuaSilenciadaAposAtalhoEComando()
    {
        using var motor = new MotorVoz(Path.GetTempPath());
        motor.DefinirEscuta(false);
        var estado = ReactorState.Ouvindo;
        motor.EstadoMudou += (_, valor) => estado = valor;
        motor.AtivarEscutaPorTecla();
        Assert.Equal(ReactorState.Mudo, estado);
        await motor.ExecutarComandoAsync("que horas são", false);
        Assert.Equal(ReactorState.Mudo, estado);
        Assert.False(motor.Voz.MicrofoneLigado);
    }
}
