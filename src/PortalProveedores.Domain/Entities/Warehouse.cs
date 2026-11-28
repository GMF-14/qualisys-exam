namespace PortalProveedores.Domain.Entities;

/// <summary>
/// Almacén. Es un catálogo de solo lectura: sus registros se crean mediante el
/// <i>seeding</i> de EF Core, no a través de la API.
/// </summary>
public class Warehouse
{
    public const int WhsCodeMaxLength = 20;
    public const int WhsNameMaxLength = 100;

    public int Id { get; private set; }

    public string WhsCode { get; private set; } = string.Empty;

    public string WhsName { get; private set; } = string.Empty;

    /// <summary>Constructor requerido por EF Core para materializar registros.</summary>
    private Warehouse()
    {
    }

    /// <summary>
    /// Crea un almacén con un Id explícito. El seeding de EF Core (<c>HasData</c>) exige
    /// claves fijas para poder generar migraciones deterministas.
    /// </summary>
    public static Warehouse Create(int id, string whsCode, string whsName)
    {
        return new Warehouse { Id = id, WhsCode = whsCode, WhsName = whsName };
    }
}
