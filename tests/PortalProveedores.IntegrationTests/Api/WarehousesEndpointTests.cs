using System.Net;
using PortalProveedores.IntegrationTests.Infrastructure;

namespace PortalProveedores.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class WarehousesEndpointTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    [Fact]
    public async Task GetAll_ReturnsSeededWarehouses()
    {
        var response = await _client.GetAsync("/api/warehouses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var codes = (await response.ReadJsonAsync()).EnumerateArray()
            .Select(w => w.GetProperty("whsCode").GetString())
            .ToList();
        Assert.Equal(["ALM01", "ALM02", "ALM03"], codes);
    }

    [Fact]
    public async Task GetById_ExistingWarehouse_ReturnsIt()
    {
        var response = await _client.GetAsync("/api/warehouses/2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var warehouse = await response.ReadJsonAsync();
        Assert.Equal("ALM02", warehouse.GetProperty("whsCode").GetString());
        Assert.Equal("Materia Prima", warehouse.GetProperty("whsName").GetString());
    }

    [Fact]
    public async Task GetById_MissingWarehouse_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync("/api/warehouses/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Post_IsNotAllowed_BecauseCatalogIsReadOnly()
    {
        var response = await _client.PostAsync("/api/warehouses", new StringContent("{}"));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
}
