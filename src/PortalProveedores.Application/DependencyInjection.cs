using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortalProveedores.Application.Common.Time;
using PortalProveedores.Application.Items;
using PortalProveedores.Application.StockEntries;
using PortalProveedores.Application.Warehouses;

namespace PortalProveedores.Application;

/// <summary>Registro de los servicios de la capa de aplicación en el contenedor de dependencias.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BusinessTimeOptions>()
            .Bind(configuration.GetSection(BusinessTimeOptions.SectionName))
            .Validate(options => IsKnownTimeZone(options.TimeZoneId),
                $"{BusinessTimeOptions.SectionName}:TimeZoneId no es una zona horaria válida.")
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IBusinessClock, BusinessClock>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IStockEntryService, StockEntryService>();

        return services;
    }

    private static bool IsKnownTimeZone(string timeZoneId) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);
}
