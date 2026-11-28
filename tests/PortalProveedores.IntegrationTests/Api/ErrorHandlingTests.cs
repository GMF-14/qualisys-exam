using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PortalProveedores.Application.Warehouses;
using PortalProveedores.IntegrationTests.Infrastructure;

namespace PortalProveedores.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class ErrorHandlingTests(ApiFixture fixture)
{
    [Fact]
    public async Task UnexpectedException_Returns500WithGenericMessageAndIsLoggedOnce()
    {
        var marker = $"boom-{Guid.NewGuid():N}";
        await using var failingFactory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IWarehouseService>();
                services.AddScoped<IWarehouseService>(_ => new ThrowingWarehouseService(new InvalidOperationException(marker)));
            }));
        using var client = failingFactory.CreateClient();

        var response = await client.GetAsync("/api/warehouses");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadJsonAsync();
        // El detalle técnico no debe filtrarse al cliente; solo queda en la bitácora.
        Assert.DoesNotContain(marker, problem.GetProperty("detail").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));

        var lines = fixture.ReadErrorLog().Split('\n');
        var entry = Assert.Single(lines, line => line.Contains(marker) && line.Contains("Tipo:"));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} [+-]\d{2}:\d{2} \[ERR\] ", entry);
        Assert.Contains("Tipo: InvalidOperationException", entry);
        Assert.Contains($"Mensaje: {marker}", entry);

        // El middleware del framework no debe registrar la misma excepción por segunda vez.
        Assert.DoesNotContain(lines, line => line.Contains("unhandled exception", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ClientError_IsLoggedAsWarningWithTypeAndMessage()
    {
        using var client = fixture.Factory.CreateClient();
        var missingId = Random.Shared.Next(1_000_000, int.MaxValue);

        await client.GetAsync($"/api/items/{missingId}");

        var entry = Assert.Single(fixture.ReadErrorLog().Split('\n'), line => line.Contains($"Id '{missingId}'"));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} [+-]\d{2}:\d{2} \[WRN\] ", entry);
        Assert.Contains("Tipo: NotFoundException", entry);
        Assert.Contains("Mensaje: No se encontró el artículo", entry);
    }

    [Fact]
    public async Task ClientError_WhenClientDoesNotAcceptJson_StillReturnsProblemDetailsAndLogsOnce()
    {
        using var client = fixture.Factory.CreateClient();
        var marker = HttpHelpers.UniqueCode("NOJSON");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/stock-entries")
        {
            Content = JsonContent.Create(new { itemCode = marker, whsCode = "ALM01", quantity = 1 }),
        };
        request.Headers.Accept.ParseAdd("text/plain");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(marker, (await response.ReadJsonAsync()).GetProperty("detail").GetString());

        // Una sola línea (WRN) y ningún registro adicional del middleware como excepción no controlada.
        var lines = fixture.ReadErrorLog().Split('\n');
        Assert.Single(lines, line => line.Contains(marker) && line.Contains("[WRN]"));
        Assert.DoesNotContain(lines, line => line.Contains("unhandled exception", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task BadHttpRequest_KeepsItsClientErrorStatusInsteadOf500()
    {
        // Simula el error que Kestrel lanza cuando el cuerpo excede el límite permitido.
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IWarehouseService>();
                services.AddScoped<IWarehouseService>(_ => new ThrowingWarehouseService(
                    new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge)));
            }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/warehouses");

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private sealed class ThrowingWarehouseService(Exception exception) : IWarehouseService
    {
        public Task<IReadOnlyList<WarehouseResponse>> ListAsync(CancellationToken cancellationToken) =>
            throw exception;

        public Task<WarehouseResponse> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            throw exception;
    }
}
