using Microsoft.Extensions.Options;
using PlantOps.Api.Configuracion;

namespace PlantOps.Api.Servicios;

public sealed class ProveedorContextoDemo : IProveedorContextoDemo
{
    private readonly ConfiguracionDemo _configuracion;

    public ProveedorContextoDemo(IOptions<ConfiguracionDemo> opciones)
    {
        _configuracion = opciones.Value;
    }

    public Guid ArrendatarioId => _configuracion.ArrendatarioId;
    public Guid PlantaId => _configuracion.PlantaId;
}
