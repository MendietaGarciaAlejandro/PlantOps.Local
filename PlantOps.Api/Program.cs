using Microsoft.EntityFrameworkCore;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Datos;
using PlantOps.Api.Modelos;
using PlantOps.Api.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<PlantOps.Api.Datos.PlantOpsContexto>(opciones =>
{
    opciones.UseNpgsql(
        builder.Configuration.GetConnectionString("PlantOps"),
        npgsql => npgsql.UseVector());
});
builder.Services.Configure<ConfiguracionOllama>(
    builder.Configuration.GetSection(ConfiguracionOllama.NombreSeccion));
builder.Services.Configure<ConfiguracionRag>(
    builder.Configuration.GetSection(ConfiguracionRag.NombreSeccion));
builder.Services.Configure<ConfiguracionDemo>(
    builder.Configuration.GetSection(ConfiguracionDemo.NombreSeccion));
builder.Services.AddSingleton<IProveedorContextoDemo, ProveedorContextoDemo>();
builder.Services.AddHttpClient<IClienteOllama, ClienteOllama>((servicio, http) =>
{
    var configuracion = servicio.GetRequiredService<Microsoft.Extensions.Options.IOptions<ConfiguracionOllama>>().Value;
    http.BaseAddress = new Uri(configuracion.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(configuracion.TiempoEsperaSegundos);
});
builder.Services.AddScoped<IServicioIngestion, ServicioIngestion>();
builder.Services.AddScoped<IServicioPreguntas, ServicioPreguntas>();
builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

using (var alcance = app.Services.CreateScope())
{
    var contexto = alcance.ServiceProvider.GetRequiredService<PlantOpsContexto>();
    await contexto.Database.MigrateAsync();

    var arrendatarios = new[]
    {
        new Arrendatario
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Nombre = "Demo Industrial Norte",
            FechaCreacion = DateTimeOffset.UtcNow
        },
        new Arrendatario
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Nombre = "Demo Industrial Sur",
            FechaCreacion = DateTimeOffset.UtcNow
        }
    };

    foreach (var arrendatario in arrendatarios)
    {
        if (!await contexto.Arrendatarios.AnyAsync(e => e.Id == arrendatario.Id))
        {
            contexto.Arrendatarios.Add(arrendatario);
        }
    }

    await contexto.SaveChangesAsync();

    var plantas = new[]
    {
        new Planta
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            ArrendatarioId = arrendatarios[0].Id,
            Codigo = "DEMO-MAD",
            Nombre = "Planta Demo Madrid"
        },
        new Planta
        {
            Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ArrendatarioId = arrendatarios[1].Id,
            Codigo = "DEMO-BAR",
            Nombre = "Planta Demo Barcelona"
        }
    };

    foreach (var planta in plantas)
    {
        if (!await contexto.Plantas.AnyAsync(e => e.Id == planta.Id))
        {
            contexto.Plantas.Add(planta);
        }
    }

    await contexto.SaveChangesAsync();
}

app.Run();
