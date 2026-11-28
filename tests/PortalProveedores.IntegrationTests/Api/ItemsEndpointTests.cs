using System.Net;
using System.Net.Http.Json;
using System.Text;
using PortalProveedores.IntegrationTests.Infrastructure;

namespace PortalProveedores.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class ItemsEndpointTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    [Fact]
    public async Task CrudFlow_CreateReadUpdateSoftDelete_Works()
    {
        var code = HttpHelpers.UniqueCode("ART");

        // Alta
        var created = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = code, itemName = "Tornillo", description = "Caja", unitPrice = 125.5m });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var id = (await created.ReadJsonAsync()).GetProperty("id").GetInt32();
        Assert.EndsWith($"/api/items/{id}", created.Headers.Location!.ToString());

        // Consulta por Id
        var fetched = await _client.GetAsync($"/api/items/{id}");
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(125.5m, (await fetched.ReadJsonAsync()).GetProperty("unitPrice").GetDecimal());

        // Modificación
        var updated = await _client.PutAsJsonAsync($"/api/items/{id}",
            new { itemName = "Tornillo galvanizado", description = "Caja", unitPrice = 130m });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedBody = await updated.ReadJsonAsync();
        Assert.Equal("Tornillo galvanizado", updatedBody.GetProperty("itemName").GetString());
        Assert.Equal(code, updatedBody.GetProperty("itemCode").GetString());

        // Lista incluye el artículo activo
        Assert.Contains(code, await GetListedCodesAsync());

        // Baja lógica
        var deleted = await _client.DeleteAsync($"/api/items/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/items/{id}")).StatusCode);
        Assert.DoesNotContain(code, await GetListedCodesAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/items/{id}")).StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateCodeWithDifferentCase_Returns409()
    {
        var code = HttpHelpers.UniqueCode("DUP");
        await CreateItemAsync(code);

        var response = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = code.ToLowerInvariant(), itemName = "Otro", unitPrice = 1m });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_CodeOfSoftDeletedItem_Returns409()
    {
        var code = HttpHelpers.UniqueCode("DEL");
        var id = await CreateItemAsync(code);
        await _client.DeleteAsync($"/api/items/{id}");

        var response = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = code, itemName = "Reutilizado", unitPrice = 1m });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidData_Returns400WithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = "", itemName = "", unitPrice = -1m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("ItemCode", out _));
        Assert.True(errors.TryGetProperty("ItemName", out _));
        Assert.True(errors.TryGetProperty("UnitPrice", out _));
    }

    [Fact]
    public async Task Create_MalformedJson_Returns400ProblemDetailsWithTypeAndTraceId()
    {
        var response = await _client.PostAsync("/api/items",
            new StringContent("""{"itemCode":"A","itemName":"B","unitPrice":"abc"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadJsonAsync();
        Assert.True(problem.TryGetProperty("type", out _));
        Assert.True(problem.TryGetProperty("traceId", out _));
        Assert.True(problem.TryGetProperty("errors", out var errors));
        // El cliente recibe mensajes en español, sin nombres de tipos internos de la aplicación.
        Assert.True(errors.TryGetProperty("$.unitPrice", out _));
        Assert.DoesNotContain("PortalProveedores.", problem.GetRawText());
    }

    [Fact]
    public async Task Create_EmptyBody_Returns400WithBodyError()
    {
        var response = await _client.PostAsync("/api/items", new StringContent("", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadJsonAsync();
        Assert.True(problem.GetProperty("errors").TryGetProperty("body", out _));
    }

    [Fact]
    public async Task Update_MissingItem_Returns404()
    {
        var response = await _client.PutAsJsonAsync("/api/items/999999",
            new { itemName = "X", unitPrice = 1m });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<int> CreateItemAsync(string code)
    {
        var response = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = code, itemName = "Artículo", unitPrice = 1m });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadJsonAsync()).GetProperty("id").GetInt32();
    }

    private async Task<List<string?>> GetListedCodesAsync() =>
        (await (await _client.GetAsync("/api/items")).ReadJsonAsync()).EnumerateArray()
            .Select(item => item.GetProperty("itemCode").GetString())
            .ToList();
}
