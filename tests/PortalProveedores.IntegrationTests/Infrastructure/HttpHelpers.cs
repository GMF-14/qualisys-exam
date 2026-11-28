using System.Net.Http.Json;
using System.Text.Json;

namespace PortalProveedores.IntegrationTests.Infrastructure;

internal static class HttpHelpers
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Código único por prueba, para que las pruebas no dependan del orden ni entre sí.</summary>
    public static string UniqueCode(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json);
}
