using System.Net;
using System.Net.Http.Json;
using PortalProveedores.IntegrationTests.Infrastructure;

namespace PortalProveedores.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class StockEntriesEndpointTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    [Theory]
    [InlineData("ALM01", "PROV2024AB12", "AB12")]
    [InlineData("ALM02", "9876", "9876")]
    [InlineData("ALM03", "abc", "0000")]
    [InlineData("ALM01", "  XY99  ", "XY99")]
    [InlineData("ALM01", null, "0000")]
    [InlineData("ALM02", "", "0000")]
    public async Task Create_ValidEntry_Returns201WithBatchNumber(string whsCode, string? tag, string expectedSuffix)
    {
        var itemCode = await CreateItemAsync();

        var response = await _client.PostAsJsonAsync("/api/stock-entries",
            new { itemCode, whsCode, quantity = 10.5m, tag });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var entry = await response.ReadJsonAsync();
        Assert.Equal($"{whsCode}-{ApiFixture.ExpectedBatchDate}-{expectedSuffix}", entry.GetProperty("batchNumber").GetString());
        Assert.Equal(10.5m, entry.GetProperty("quantity").GetDecimal());
    }

    [Fact]
    public async Task Create_ItemSoftDeleted_Returns400()
    {
        var itemCode = await CreateItemAsync();
        await DeleteItemByCodeAsync(itemCode);

        var response = await _client.PostAsJsonAsync("/api/stock-entries",
            new { itemCode, whsCode = "ALM01", quantity = 1m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownWarehouse_Returns400()
    {
        var itemCode = await CreateItemAsync();

        var response = await _client.PostAsJsonAsync("/api/stock-entries",
            new { itemCode, whsCode = "ZZZ99", quantity = 1m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Contains("ZZZ99", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Create_InvalidTagAndQuantity_Returns400WithFieldErrors()
    {
        var itemCode = await CreateItemAsync();

        var response = await _client.PostAsJsonAsync("/api/stock-entries",
            new { itemCode, whsCode = "ALM01", quantity = 0m, tag = "AB-12" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Quantity", out _));
        Assert.True(errors.TryGetProperty("Tag", out _));
    }

    [Fact]
    public async Task GetById_AfterItemWasSoftDeleted_StillReturnsHistory()
    {
        var itemCode = await CreateItemAsync();
        var created = await _client.PostAsJsonAsync("/api/stock-entries",
            new { itemCode, whsCode = "ALM01", quantity = 2m, tag = "HIST1234" });
        var entryId = (await created.ReadJsonAsync()).GetProperty("id").GetInt32();
        await DeleteItemByCodeAsync(itemCode);

        var response = await _client.GetAsync($"/api/stock-entries/{entryId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var entry = await response.ReadJsonAsync();
        Assert.Equal(itemCode, entry.GetProperty("itemCode").GetString());
        Assert.EndsWith("Z", entry.GetProperty("createdAtUtc").GetString());
    }

    [Fact]
    public async Task GetById_MissingEntry_Returns404()
    {
        var response = await _client.GetAsync("/api/stock-entries/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<string> CreateItemAsync()
    {
        var code = HttpHelpers.UniqueCode("STK");
        var response = await _client.PostAsJsonAsync("/api/items",
            new { itemCode = code, itemName = "Artículo", unitPrice = 1m });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return code;
    }

    private async Task DeleteItemByCodeAsync(string code)
    {
        var items = (await (await _client.GetAsync("/api/items")).ReadJsonAsync()).EnumerateArray();
        var id = items.Single(item => item.GetProperty("itemCode").GetString() == code).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/items/{id}")).StatusCode);
    }
}
