# Arquitectura — Portal de Proveedores API

Este documento describe cómo está organizada la solución, por qué se tomó cada decisión importante y cómo interactúan sus componentes. Para instrucciones de ejecución, ver el [README](../README.md).

---

## 1. Visión general

La solución sigue **Clean Architecture** de forma pragmática: cuatro proyectos de código y dos de pruebas. Las reglas de negocio (dominio y casos de uso) no dependen de ASP.NET Core ni de EF Core; los detalles técnicos se conectan desde fuera mediante interfaces.

```mermaid
flowchart TB
    subgraph Presentacion["Presentación"]
        Api["PortalProveedores.Api<br/>Controladores · Manejo de errores · Serilog · OpenAPI/Swagger · Program.cs"]
    end
    subgraph Nucleo["Núcleo (sin dependencias técnicas)"]
        Application["PortalProveedores.Application<br/>Servicios · DTOs · Validadores · Interfaces · Reloj de negocio"]
        Domain["PortalProveedores.Domain<br/>Entidades · BatchNumberGenerator"]
    end
    subgraph Detalles["Detalles técnicos"]
        Infrastructure["PortalProveedores.Infrastructure<br/>DbContext · Configuraciones · Migraciones · Repositorios"]
        SQL[("SQL Server")]
    end

    Api --> Application
    Api -->|"solo para registrar dependencias"| Infrastructure
    Application --> Domain
    Infrastructure -->|"implementa interfaces de"| Application
    Infrastructure --> SQL
```

**Regla de dependencias:** Domain no referencia a nadie. Application solo referencia a Domain. Infrastructure implementa las interfaces que define Application. Api compone todo. La referencia de Api a Infrastructure existe únicamente para la composición en `Program.cs` (`AddInfrastructure(...)` y la aplicación opcional de migraciones con `ApplyDatabaseMigrationsAsync()`): los controladores nunca usan clases de infraestructura.

## 2. Responsabilidades por componente

### Domain
| Componente | Responsabilidad |
|---|---|
| `Item` | Artículo con setters privados. Expone `Create`, `Update` (nombre, descripción y precio; el `ItemCode` es inmutable) y `MarkAsDeleted` (baja lógica con fecha). |
| `Warehouse` | Almacén de solo lectura. `Create` recibe un Id explícito porque el seeding con `HasData` exige claves fijas. |
| `StockEntry` | Entrada de mercancía. `Register` normaliza el TAG y genera el lote en el momento del registro. |
| `BatchNumberGenerator` | Regla del lote como **función pura**: recibe el código de almacén, la fecha de negocio y el TAG. No consulta el reloj, así que se prueba de forma determinista. |

Las longitudes máximas (`ItemCodeMaxLength`, etc.) se definen como constantes en las entidades y las reutilizan tanto la configuración de EF Core como los validadores. Así la base de datos y la validación de entrada no pueden contradecirse.

### Application
| Componente | Responsabilidad |
|---|---|
| `ItemService`, `WarehouseService`, `StockEntryService` | Casos de uso: validan, aplican reglas, coordinan repositorios y confirman con la Unit of Work. |
| Validadores (FluentValidation) | Reglas de entrada: obligatorios, longitudes, rangos, precisión decimal y TAG alfanumérico. |
| `IItemRepository`, `IWarehouseRepository`, `IStockEntryRepository`, `IUnitOfWork` | Contratos de persistencia definidos por quien los usa (inversión de dependencias). |
| `NotFoundException`, `ConflictException`, `BusinessRuleException` | Errores con significado de negocio; la API los traduce a 404, 409 y 400. |
| `IBusinessClock` / `BusinessClock` | Separa el instante técnico (UTC) de la fecha de negocio (zona horaria configurable). Se basa en `TimeProvider`, que en las pruebas se sustituye por `FakeTimeProvider`. |

### Infrastructure
| Componente | Responsabilidad |
|---|---|
| `PortalProveedoresDbContext` | Mapeo con EF Core. Implementa `IUnitOfWork` y traduce los errores 2601/2627 de SQL Server (violación de unicidad) a `ConflictException`. |
| `*Configuration` | Tablas, longitudes, `decimal(18,4)`, índices, claves foráneas `Restrict`, filtro de baja lógica y seeding de almacenes. |
| `UtcDateTimeConverter` | Marca como UTC las fechas leídas de `datetime2`, que no guarda la zona horaria. |
| Repositorios | Consultas específicas; las de solo lectura usan `AsNoTracking`. |
| `ApplyDatabaseMigrationsAsync` | Aplicación opcional de migraciones al arrancar (usada en Docker). |

### Api
| Componente | Responsabilidad |
|---|---|
| Controladores | Traducen HTTP a casos de uso y documentan cada respuesta posible para OpenAPI. No contienen lógica de negocio. |
| `GlobalExceptionHandler` | Convierte cualquier excepción en ProblemDetails y la registra en la bitácora (4xx como advertencia, 5xx como error). |
| `InvalidModelStateResponse` | Da el mismo formato (y registro) a las solicitudes con JSON mal formado, que no llegan al manejador de excepciones. |
| `LoggingSetup` | Serilog con consola y archivo de texto (advertencias y errores) en una ruta configurable. |
| `OpenApiSetup` | Documento OpenAPI 3.1 y Swagger UI, controlados por configuración. |

## 3. Flujo de una solicitud: registrar una entrada de mercancía

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant Ctrl as StockEntriesController
    participant S as StockEntryService
    participant V as Validador
    participant R as Repositorios
    participant D as StockEntry / BatchNumberGenerator
    participant U as UnitOfWork (DbContext)
    participant DB as SQL Server

    C->>Ctrl: POST /api/stock-entries
    Ctrl->>S: CreateAsync(request)
    S->>V: ValidateAndThrowAsync
    V-->>S: OK (o ValidationException → 400)
    S->>R: GetByCodeAsync(ItemCode), solo activos
    R->>DB: SELECT
    S->>R: GetByCodeAsync(WhsCode)
    R->>DB: SELECT
    Note over S: Inexistente o dado de baja → BusinessRuleException → 400
    S->>D: StockEntry.Register(item, almacén, cantidad, tag, utcNow, fechaNegocio)
    D-->>S: Entrada con BatchNumber = WhsCode-yyyyMMdd-sufijo
    S->>U: SaveChangesAsync
    U->>DB: INSERT
    S-->>Ctrl: StockEntryResponse
    Ctrl-->>C: 201 Created + Location
```

Si cualquier paso lanza una excepción, el `GlobalExceptionHandler` la registra y responde con ProblemDetails. El controlador no necesita bloques `try/catch`.

## 4. Decisiones de diseño importantes

| Decisión | Alternativas consideradas | Motivo |
|---|---|---|
| Clean Architecture con 4 proyectos | Un solo proyecto con carpetas | El enunciado evalúa la estructura del proyecto. La separación física impide, gracias al compilador, que el dominio dependa de EF Core o de ASP.NET Core. |
| Repositorios específicos + Unit of Work | Usar `DbContext` directamente en los servicios; repositorio genérico | Mantiene Application independiente de EF Core y expresa consultas con intención de negocio (`CodeExistsAsync` incluye bajas lógicas). El genérico expondría operaciones que no aplican (p. ej. escribir almacenes). |
| `DbContext` como Unit of Work | Clase `UnitOfWork` envolvente | El `DbContext` ya agrupa los cambios en una transacción; una clase extra solo añadiría indirección. |
| Servicios en lugar de CQRS/MediatR | CQRS con MediatR | Con 9 endpoints, la separación de comandos y consultas y un mediador añaden complejidad sin beneficio. |
| Validación explícita en los servicios | Validación automática del pipeline de MVC | La autovalidación de FluentValidation para MVC está obsoleta. Además, validar en el servicio protege el caso de uso con independencia de quién lo invoque, y es fácil de probar. |
| Excepciones semánticas + manejador global | Tipo `Result<T>` | Para este alcance, las excepciones con un único punto de traducción mantienen los servicios legibles y garantizan un formato uniforme. |
| Lote como función pura con la fecha inyectada | Calcular `DateTime.Now` dentro de la regla | Hace la regla determinista y verificable con cualquier fecha; la zona horaria se decide una sola vez, en `BusinessClock`. |
| Fecha del lote en zona horaria de negocio | UTC | Evita que las entradas capturadas por la tarde en Hermosillo (UTC-7) queden con la fecha del día siguiente. |
| Índice único sin filtro en `ItemCode` | Índice filtrado (`WHERE IsDeleted = 0`) para permitir reutilizar códigos | Conserva la trazabilidad del historial: un código siempre identifica al mismo artículo. |
| Migraciones como camino principal; aplicación automática solo opcional | `EnsureCreated`; migrar siempre al arrancar | El enunciado pide `Update-Database`. `EnsureCreated` omite las migraciones. En Docker conviene que la base se cree sola. |
| OpenAPI oficial de Microsoft + Swagger UI | Swashbuckle completo | Desde .NET 9 la generación del documento es oficial en ASP.NET Core y soporta OpenAPI 3.1 y los comentarios XML. Swagger UI solo se usa como visor. |
| Serilog con archivo solo para advertencias y errores | `ILogger` con un proveedor de archivo propio | Serilog es estándar, robusto (archivos por día, escritura compartida) y configurable; el archivo queda dedicado a errores, como pide el enunciado. |

## 5. Interacción con la base de datos

- **Code-First:** el modelo de C# y las clases `IEntityTypeConfiguration<T>` son la fuente de verdad. Las migraciones se generan con `dotnet ef migrations add` y se aplican con `Update-Database` o `dotnet ef database update`.
- **Seeding:** los almacenes se declaran con `HasData` y viajan dentro de la migración (`InsertData`). Por eso existen en cuanto se crea la base, sin depender de código de arranque.
- **Baja lógica:** un filtro global (`HasQueryFilter(!IsDeleted)`) oculta los artículos dados de baja en todas las consultas. Se omite explícitamente (`IgnoreQueryFilters`) en dos casos: al verificar la unicidad del código y al consultar una entrada histórica.
- **Concurrencia en la unicidad:** el servicio verifica que el código no exista para dar un mensaje claro. El índice único es la garantía final: si dos solicitudes simultáneas pasan la verificación, la segunda recibe `409` gracias a la traducción de errores en la Unit of Work.
- **Resiliencia:** `EnableRetryOnFailure` reintenta los fallos transitorios de conexión, por ejemplo mientras SQL Server termina de arrancar.
- **Seguimiento de cambios:** las consultas de solo lectura usan `AsNoTracking`. Las que obtienen entidades que luego se modifican o se asocian a una entrada nueva se rastrean, para que EF Core no intente insertarlas de nuevo.

## 6. Comunicación de la API

- REST sobre HTTP con JSON (*camelCase*). Rutas en plural y con guiones: `/api/items`, `/api/warehouses`, `/api/stock-entries`.
- Las creaciones responden `201 Created` con el encabezado `Location`; las bajas, `204 No Content`.
- Los errores siguen ProblemDetails (RFC 9457) con `traceId` para correlacionarlos con la bitácora.
- La documentación OpenAPI 3.1 se publica en `/openapi/v1.json` y Swagger UI en `/swagger`.

## 7. Arquitectura de Docker

```mermaid
flowchart LR
    Usuario(["Navegador / cliente HTTP"]) -->|"localhost:8080"| API
    Dev(["dotnet ef / herramientas locales"]) -.->|"localhost:1433"| SQL

    subgraph Red["Red Docker: portal-proveedores-network"]
        API["api<br/>aspnet:10.0 · usuario sin privilegios<br/>puerto 8080"]
        SQL["sqlserver<br/>SQL Server 2022 Developer<br/>healthcheck: SELECT 1"]
        API -->|"Server=sqlserver,1433"| SQL
    end

    SQL --- VolDatos[("volumen<br/>sqlserver-data")]
    API --- VolLogs[("volumen<br/>api-logs")]
    Env[/".env (MSSQL_SA_PASSWORD, puertos)"/] -.-> API
    Env -.-> SQL
```

- **Arranque ordenado:** `api` declara `depends_on: sqlserver: condition: service_healthy`. El *healthcheck* de SQL Server ejecuta una consulta real, así que la API no intenta conectarse antes de que la base acepte consultas. Al iniciar, la API aplica las migraciones.
- **Imagen multi-etapa:** se compila con el SDK y se ejecuta sobre `aspnet:10.0` (solo el runtime). La restauración de paquetes queda en una capa cacheable.
- **Seguridad:** la API se ejecuta con el usuario sin privilegios `app`. Las credenciales provienen de `.env` (excluido de git) y nunca están en el código ni en `appsettings.json`.
- **Persistencia:** los datos de SQL Server y la bitácora de errores viven en volúmenes con nombre y sobreviven a `docker compose down`.
- **Modo híbrido:** `docker compose up -d sqlserver` levanta solo la base de datos, para ejecutar la API localmente con `dotnet run`.
- **Apple Silicon:** la imagen de SQL Server solo existe para amd64; Docker Desktop la ejecuta con emulación.

## 8. Estrategia de pruebas

```mermaid
flowchart LR
    U["Pruebas unitarias<br/>regla del lote · reloj · validadores · servicios con dobles"] --> I["Pruebas de integración<br/>API completa + SQL Server real (Testcontainers)<br/>migraciones · endpoints · errores · bitácora"]
```

- **Unitarias:** rápidas y sin infraestructura. Cubren los casos límite de la regla del lote y del cambio de día entre UTC y Hermosillo.
- **Integración:** usan un SQL Server real, no el proveedor en memoria de EF Core, porque solo así se verifican el índice único, la intercalación sin distinción de mayúsculas, los filtros y las migraciones reales. La fecha se fija con `FakeTimeProvider` para comprobar lotes exactos.
