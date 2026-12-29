using PlantOps.Api.Servicios;

namespace PlantOps.Tests;

public sealed class ServicioPreguntasPruebas
{
    [Fact]
    public void SinFragmentosDebeAbstenerse()
    {
        var resultado = ServicioPreguntas.DebeAbstenerse([], 0.65);

        Assert.True(resultado);
    }

    [Fact]
    public void FragmentoPorDebajoDelUmbralDebePermitirRespuesta()
    {
        var fragmento = new FragmentoRecuperado(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Manual B-104",
            2,
            "Incidencia IH-01",
            0.585,
            1);

        var resultado = ServicioPreguntas.DebeAbstenerse([fragmento], 0.65);

        Assert.False(resultado);
    }

    [Fact]
    public void FragmentoPorEncimaDelUmbralDebeAbstenerse()
    {
        var fragmento = new FragmentoRecuperado(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Manual B-104",
            2,
            "Mantenimiento general",
            0.672,
            1);

        var resultado = ServicioPreguntas.DebeAbstenerse([fragmento], 0.65);

        Assert.True(resultado);
    }

    [Fact]
    public void CoincidenciaTextualPermiteRespuestaAunqueLaDistanciaVectorialSupereElUmbral()
    {
        var fragmento = new FragmentoRecuperado(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Manual B-104",
            2,
            "Rodamiento con vibración",
            0.8,
            1,
            CoincidenciaTextual: true);

        var resultado = ServicioPreguntas.DebeAbstenerse([fragmento], 0.65);

        Assert.False(resultado);
    }
}
