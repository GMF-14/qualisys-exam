using Microsoft.AspNetCore.Mvc;
using PortalProveedores.Api.Configuration;
using PortalProveedores.Api.ErrorHandling;
using PortalProveedores.Application;
using PortalProveedores.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddErrorFileLogging();

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddApiDocumentation();

var app = builder.Build();

// Opcional y desactivado por defecto: en Docker crea la base de datos al primer arranque.
// En desarrollo local el camino documentado es Update-Database / dotnet ef database update.
if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await app.Services.ApplyDatabaseMigrationsAsync();
}

app.UseExceptionHandler();
// Da formato ProblemDetails también a los errores sin cuerpo, como una ruta inexistente (404).
app.UseStatusCodePages();

app.UseApiDocumentation();
app.MapControllers();

await app.RunAsync();

/// <summary>
/// Se expone la clase generada por las instrucciones de nivel superior para que las pruebas
/// de integración puedan levantar la API con <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
public partial class Program;
