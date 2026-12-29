using System.Net;
using Microsoft.Extensions.Options;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Servicios;

namespace PlantOps.Tests;

public sealed class ClienteOllamaPruebas
{
    [Fact]
    public async Task ServicioNoDisponible_DevuelveErrorControlado()
    {
        var cliente = CrearCliente((_, _) => throw new HttpRequestException("Conexión rechazada"));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cliente.GenerarEmbeddingAsync("consulta", CancellationToken.None));
        Assert.Contains("Ollama no está disponible", error.Message);
    }

    [Fact]
    public async Task TiempoAgotado_DevuelveErrorControlado()
    {
        var cliente = CrearCliente((_, _) => throw new TaskCanceledException());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cliente.GenerarRespuestaAsync("consulta", "contexto", CancellationToken.None));
        Assert.Contains("Ollama agotó el tiempo", error.Message);
    }

    [Fact]
    public async Task CancelacionDelUsuario_SePropaga()
    {
        using var cancelacion = new CancellationTokenSource();
        cancelacion.Cancel();
        var cliente = CrearCliente((_, token) => throw new OperationCanceledException(token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            cliente.GenerarEmbeddingAsync("consulta", cancelacion.Token));
    }

    [Fact]
    public async Task ModeloAusente_IndicaComoDescargarlo()
    {
        var cliente = CrearCliente((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cliente.GenerarEmbeddingAsync("consulta", CancellationToken.None));
        Assert.Contains("ollama pull", error.Message);
    }

    private static ClienteOllama CrearCliente(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> enviar) =>
        new(new HttpClient(new Manejador(enviar)) { BaseAddress = new Uri("http://localhost:11434") },
            Options.Create(new ConfiguracionOllama()));

    private sealed class Manejador(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> enviar) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken token) =>
            enviar(solicitud, token);
    }
}
