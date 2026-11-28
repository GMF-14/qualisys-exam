using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.MsSql;

namespace PortalProveedores.IntegrationTests.Infrastructure;

/// <summary>
/// Un único SQL Server real (Testcontainers) para toda la ejecución: arrancarlo es lento,
/// sobre todo con emulación amd64 en Apple Silicon, y la memoria de Docker es limitada.
/// La base se crea con las migraciones reales al levantar la API, igual que en Docker.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    /// <summary>
    /// Instante fijo: 05:30 UTC del 29 es todavía el 28 en Hermosillo, de modo que las pruebas
    /// de lote verifican también que se usa la fecha de negocio y no la fecha UTC.
    /// </summary>
    public static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 29, 5, 30, 0, TimeSpan.Zero);

    public const string ExpectedBatchDate = "20261128";

    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string LogDirectory { get; } =
        Path.Combine(Path.GetTempPath(), "portal-proveedores-tests", Guid.NewGuid().ToString("N"));

    public PortalProveedoresApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();

        var connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
        {
            InitialCatalog = "PortalProveedoresTests",
        }.ConnectionString;

        Factory = new PortalProveedoresApiFactory(connectionString, Path.Combine(LogDirectory, "errores-.log"));

        // Crear el cliente fuerza el arranque de la API, que aplica las migraciones.
        Factory.CreateClient().Dispose();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _sqlServer.DisposeAsync();

        if (Directory.Exists(LogDirectory))
        {
            Directory.Delete(LogDirectory, recursive: true);
        }
    }

    /// <summary>Lee la bitácora sin bloquearla, porque Serilog la mantiene abierta.</summary>
    public string ReadErrorLog()
    {
        if (!Directory.Exists(LogDirectory))
        {
            return string.Empty;
        }

        return string.Concat(Directory.GetFiles(LogDirectory, "errores-*.log").Select(path =>
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }));
    }
}

public sealed class PortalProveedoresApiFactory(string connectionString, string logFilePath)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting se aplica antes de que Program.cs lea la configuración, a diferencia de
        // ConfigureAppConfiguration; AddInfrastructure lee la cadena de conexión de inmediato.
        builder.UseSetting("ConnectionStrings:PortalProveedores", connectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("ErrorLogging:FilePath", logFilePath);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(ApiFixture.FixedUtcNow));
        });
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
