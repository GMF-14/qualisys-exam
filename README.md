# Portal de Proveedores — Web API

Web API RESTful que sirve como backend de un Portal de Proveedores. Gestiona el catálogo de artículos, el catálogo de almacenes y el registro de entradas de mercancía, con generación automática del número de lote.

Construida con **.NET 10 (LTS)**, **ASP.NET Core Web API**, **Entity Framework Core 10 (Code-First)** y **SQL Server**. Documentada con **OpenAPI 3.1 / Swagger UI**.

> Documentación complementaria:
> - [ARQUITECTURA.md](docs/ARQUITECTURA.md): capas, decisiones de diseño y diagramas.
> - [HERRAMIENTAS_Y_TECNOLOGIAS.md](docs/HERRAMIENTAS_Y_TECNOLOGIAS.md): herramientas, bibliotecas y herramientas externas utilizadas (incluido el asistente de IA).

---

## Contenido

1. [Problema y solución](#1-problema-y-solución)
2. [Funcionalidades](#2-funcionalidades)
3. [Tecnologías](#3-tecnologías)
4. [Arquitectura](#4-arquitectura)
5. [Estructura del proyecto](#5-estructura-del-proyecto)
6. [Patrones de diseño y principios SOLID](#6-patrones-de-diseño-y-principios-solid)
7. [Base de datos](#7-base-de-datos)
8. [Configuración de la cadena de conexión](#8-configuración-de-la-cadena-de-conexión)
9. [Ejecución con Docker](#9-ejecución-con-docker-recomendada)
10. [Ejecución local sin Docker](#10-ejecución-local-sin-docker)
11. [Documentación de la API (Swagger)](#11-documentación-de-la-api-swagger)
12. [Manejo de errores y bitácora](#12-manejo-de-errores-y-bitácora)
13. [Pruebas](#13-pruebas)
14. [Variables de entorno](#14-variables-de-entorno)
15. [Decisiones de interpretación](#15-decisiones-de-interpretación-del-enunciado)
16. [Solución de problemas](#16-solución-de-problemas)

---

## 1. Problema y solución

Un portal de proveedores necesita mantener un catálogo de artículos, conocer los almacenes disponibles y registrar la mercancía que entra a cada almacén, identificando cada entrada con un **lote interno** trazable.

La solución es una API REST organizada en capas (Clean Architecture). Las reglas de negocio viven en el dominio y en la capa de aplicación, y la persistencia queda aislada en la infraestructura. Cada error se devuelve en un formato estandarizado (ProblemDetails) y se registra en un archivo de texto.

## 2. Funcionalidades

| Módulo | Endpoints | Notas |
|---|---|---|
| **Artículos** | `GET /api/items`, `GET /api/items/{id}`, `POST /api/items`, `PUT /api/items/{id}`, `DELETE /api/items/{id}` | `ItemCode` único. La eliminación es una **baja lógica**. |
| **Almacenes** | `GET /api/warehouses`, `GET /api/warehouses/{id}` | Solo lectura. Los registros se crean con el **seeding de EF Core** (`HasData`). |
| **Entradas de mercancía** | `POST /api/stock-entries`, `GET /api/stock-entries/{id}` | Genera el **BatchNumber** automáticamente. |

**Regla del lote (BatchNumber):** `[WhsCode]-[yyyyMMdd]-[últimos 4 caracteres del TAG]`. Si el TAG viene vacío o tiene menos de 4 caracteres, la última sección es `0000`.

| WhsCode | TAG | Lote (registrado el 28/11/2026) |
|---|---|---|
| `ALM01` | `PROV2024AB12` | `ALM01-20261128-AB12` |
| `ALM01` | `AB12` (exactamente 4) | `ALM01-20261128-AB12` |
| `ALM02` | `abc` (menos de 4) | `ALM02-20261128-0000` |
| `ALM03` | *(omitido o vacío)* | `ALM03-20261128-0000` |

Almacenes sembrados: `ALM01` Almacén General, `ALM02` Materia Prima y `ALM03` Producto Terminado.

## 3. Tecnologías

| Área | Tecnología |
|---|---|
| Plataforma | .NET 10 (LTS), C# 14, ASP.NET Core Web API (controladores) |
| Persistencia | Entity Framework Core 10 (Code-First, migraciones), SQL Server 2022 |
| Validación | FluentValidation 12 |
| Bitácora | Serilog (consola + archivo de texto) |
| Documentación | Microsoft.AspNetCore.OpenApi (OpenAPI 3.1) + Swagger UI |
| Pruebas | xUnit, WebApplicationFactory, Testcontainers (SQL Server real), FakeTimeProvider |
| Contenedores | Docker, Docker Compose |

El detalle de cada herramienta y el motivo de su elección están en [HERRAMIENTAS_Y_TECNOLOGIAS.md](docs/HERRAMIENTAS_Y_TECNOLOGIAS.md).

## 4. Arquitectura

Se eligió **Clean Architecture** con cuatro proyectos. Las dependencias apuntan hacia el dominio:

```mermaid
flowchart LR
    Api["PortalProveedores.Api<br/>(HTTP, Swagger, errores, bitácora)"] --> Application
    Api --> Infrastructure
    Infrastructure["PortalProveedores.Infrastructure<br/>(EF Core, SQL Server, repositorios)"] --> Application
    Application["PortalProveedores.Application<br/>(casos de uso, DTOs, validación, contratos)"] --> Domain["PortalProveedores.Domain<br/>(entidades, regla del lote)"]
```

| Capa | Responsabilidad |
|---|---|
| **Domain** | Entidades (`Item`, `Warehouse`, `StockEntry`) con setters privados y métodos de dominio, y la regla del lote (`BatchNumberGenerator`, una función pura). No depende de ningún framework. |
| **Application** | Casos de uso (`ItemService`, `WarehouseService`, `StockEntryService`), DTOs, validadores, excepciones semánticas y las **interfaces** de persistencia y de reloj. No conoce EF Core. |
| **Infrastructure** | `DbContext`, configuración de entidades, seeding, migraciones e implementación de los repositorios y de la Unit of Work. |
| **Api** | Controladores delgados, manejo global de excepciones, bitácora, OpenAPI/Swagger y composición de dependencias (`Program.cs`). |

El detalle, con diagramas de flujo, del modelo de datos y de Docker, está en [ARQUITECTURA.md](docs/ARQUITECTURA.md).

## 5. Estructura del proyecto

```text
qualisys-exam/
├── src/
│   ├── PortalProveedores.Domain/          # Entidades y regla del lote
│   ├── PortalProveedores.Application/     # Casos de uso, DTOs, validadores, contratos
│   │   ├── Common/                        # Excepciones, interfaces de persistencia, reloj de negocio
│   │   ├── Items/  Warehouses/  StockEntries/
│   │   └── DependencyInjection.cs
│   ├── PortalProveedores.Infrastructure/  # EF Core y SQL Server
│   │   ├── Persistence/                   # DbContext, configuraciones, convertidores, migraciones
│   │   ├── Repositories/
│   │   └── DependencyInjection.cs
│   └── PortalProveedores.Api/             # Controladores, errores, bitácora, Swagger, Dockerfile
├── tests/
│   ├── PortalProveedores.UnitTests/         # Dominio, validadores, servicios
│   └── PortalProveedores.IntegrationTests/  # API completa contra SQL Server real
├── docs/                                  # Arquitectura y herramientas utilizadas
├── .github/                               # Integración continua (GitHub Actions) y Dependabot
├── .vscode/                               # Extensiones, tareas y depuración para VS Code
├── docker-compose.yml   .env.example   .dockerignore
├── .editorconfig                          # Estilo de código (lo aplican el IDE, dotnet format y la compilación)
├── .gitattributes                         # Fin de línea LF en todos los sistemas operativos
├── Directory.Build.props                  # Configuración común de compilación
├── global.json                            # Versión del SDK de .NET
├── dotnet-tools.json                      # Herramienta local dotnet-ef
└── PortalProveedores.sln
```

## 6. Patrones de diseño y principios SOLID

| Patrón | Dónde | Por qué |
|---|---|---|
| **Clean Architecture / capas** | Toda la solución | Separa las reglas de negocio de los detalles técnicos (HTTP, base de datos), lo que facilita probarlas y cambiarlas. |
| **Repository** (uno por entidad, no genérico) | `Application/Common/Persistence`, `Infrastructure/Repositories` | La capa de aplicación no depende de EF Core. Cada repositorio expone solo las consultas que el negocio necesita (p. ej. `CodeExistsAsync`, que incluye bajas lógicas). |
| **Unit of Work** | `IUnitOfWork`, implementada por el `DbContext` | Confirma en una transacción los cambios de varios repositorios y traduce las violaciones de unicidad a `409 Conflict`. El `DbContext` ya es una unidad de trabajo, así que no se añadió una clase envolvente. |
| **Inyección de dependencias** | `DependencyInjection.cs` de cada capa | Cada capa registra sus propios servicios; `Program.cs` solo los compone. |
| **Service Layer** | `*Service` en Application | Un punto por caso de uso que orquesta validación, reglas y persistencia; los controladores quedan delgados. |
| **DTO** | `*Request` / `*Response` | El contrato HTTP no expone las entidades: el `ItemCode` no puede modificarse por accidente y el modelo interno puede evolucionar sin romper la API. |
| **Options** | `BusinessTimeOptions`, `ErrorLoggingOptions` | Configuración tipada, validada al arrancar. |
| **Global exception handler** | `GlobalExceptionHandler` (`IExceptionHandler`) | Un único punto convierte excepciones en ProblemDetails y las registra, sin try/catch repetidos. |
| **Domain model** | Entidades con setters privados y métodos (`Update`, `MarkAsDeleted`, `Register`) | El estado solo cambia por operaciones válidas del negocio. |

Se descartaron a propósito, por ser excesivos para el alcance del examen: **CQRS/MediatR**, **AutoMapper** (el mapeo manual es explícito y trivial) y el **repositorio genérico**.

**SOLID aplicado:**
- **S** (responsabilidad única): controladores (HTTP), servicios (casos de uso), validadores (entrada), repositorios (datos) y generador de lotes (regla) tienen una sola razón de cambio.
- **O** (abierto/cerrado): la aplicación se extiende sin modificar lo existente. Por ejemplo, un nuevo caso de uso o endpoint se agrega con sus propias clases (servicio, validador, controlador) y hereda automáticamente el manejo de errores, la validación y la bitácora, sin cambiar las capas ni el código existente.
- **L** (sustitución de Liskov): las implementaciones de repositorio, del reloj (`TimeProvider` / `FakeTimeProvider`) y de la Unit of Work son intercambiables; las pruebas lo aprovechan.
- **I** (segregación de interfaces): interfaces pequeñas y específicas (`IWarehouseRepository` es de solo lectura) en lugar de un repositorio genérico con métodos que no aplican.
- **D** (inversión de dependencias): la capa de aplicación define las interfaces y la infraestructura las implementa.

## 7. Base de datos

### Modelo

```mermaid
erDiagram
    Items ||--o{ StockEntries : "ItemId"
    Warehouses ||--o{ StockEntries : "WarehouseId"
    Items {
        int Id PK
        nvarchar(50) ItemCode UK
        nvarchar(200) ItemName
        nvarchar(1000) Description
        decimal(18_4) UnitPrice
        bit IsDeleted
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc "nullable"
        datetime2 DeletedAtUtc "nullable"
    }
    Warehouses {
        int Id PK
        nvarchar(20) WhsCode UK
        nvarchar(100) WhsName
    }
    StockEntries {
        int Id PK
        int ItemId FK
        int WarehouseId FK
        decimal(18_4) Quantity
        nvarchar(50) Tag "nullable"
        nvarchar(34) BatchNumber "indexado, no único"
        datetime2 CreatedAtUtc
    }
```

- **Índices únicos:** `Items.ItemCode` (también entre artículos dados de baja) y `Warehouses.WhsCode`.
- **Baja lógica:** filtro global de EF Core (`!IsDeleted`); las consultas que necesitan el historial lo omiten explícitamente.
- **Claves foráneas** con `Restrict`: una entrada de mercancía nunca pierde su artículo ni su almacén.
- **Fechas** en UTC. El lote usa la fecha de la zona horaria del negocio (ver la sección 15).

### Code-First y migraciones

La base de datos se genera a partir del modelo de C#. La migración `InitialCreate` (en `src/PortalProveedores.Infrastructure/Persistence/Migrations`) crea tablas, índices y claves, e **inserta los almacenes** definidos con `HasData`. No se incluye ningún archivo `.bak`.

**Visual Studio (Consola del Administrador de Paquetes):**

1. Proyecto de inicio: `PortalProveedores.Api`.
2. En la consola, *Proyecto predeterminado*: `PortalProveedores.Infrastructure`.
3. Ejecutar:

```powershell
Update-Database
```

**CLI de .NET (cualquier sistema operativo):**

```bash
dotnet tool restore     # instala dotnet-ef 10 definido en dotnet-tools.json
dotnet ef database update --project src/PortalProveedores.Infrastructure --startup-project src/PortalProveedores.Api
```

En Docker las migraciones se aplican automáticamente al arrancar (`Database__ApplyMigrationsOnStartup=true`). Fuera de Docker esta opción está desactivada, y el camino es el comando anterior.

## 8. Configuración de la cadena de conexión

La API lee la cadena llamada **`PortalProveedores`**. El valor por defecto en `src/PortalProveedores.Api/appsettings.json` usa **SQL Server LocalDB** con autenticación de Windows, que se instala junto con Visual Studio y no requiere credenciales:

```json
"ConnectionStrings": {
  "PortalProveedores": "Server=(localdb)\\MSSQLLocalDB;Database=PortalProveedoresDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Para usar otra instancia, cambie ese valor o, mejor aún si lleva contraseña, defina una **variable de entorno** (tiene prioridad sobre el archivo y evita guardar credenciales en el repositorio):

| Escenario | Cadena de conexión |
|---|---|
| SQL Server Express (Windows) | `Server=.\SQLEXPRESS;Database=PortalProveedoresDb;Trusted_Connection=True;TrustServerCertificate=True` |
| SQL Server con usuario y contraseña | `Server=localhost,1433;Database=PortalProveedoresDb;User Id=sa;Password=<su-contraseña>;TrustServerCertificate=True` |

```powershell
# PowerShell
$env:ConnectionStrings__PortalProveedores = "Server=localhost,1433;Database=PortalProveedoresDb;User Id=sa;Password=<su-contraseña>;TrustServerCertificate=True"
```

```bash
# bash / zsh
export ConnectionStrings__PortalProveedores="Server=localhost,1433;Database=PortalProveedoresDb;User Id=sa;Password=<su-contraseña>;TrustServerCertificate=True"
```

La variable debe definirse en la misma terminal en la que se ejecutan `dotnet ef` y `dotnet run`.

## 9. Ejecución con Docker (recomendada)

**Requisitos:** Docker Desktop (o Docker Engine con Compose v2) y al menos 2 GB de memoria asignados a Docker (requisito de SQL Server).

```bash
cp .env.example .env      # en Windows: copy .env.example .env
# Edite .env y defina una contraseña propia en MSSQL_SA_PASSWORD
docker compose up --build
```

| Servicio | URL |
|---|---|
| Swagger UI | http://localhost:8080/swagger |
| Documento OpenAPI | http://localhost:8080/openapi/v1.json |
| SQL Server | `localhost,1433` (usuario `sa`, contraseña de `.env`) |

Qué ocurre al arrancar:
1. `sqlserver` arranca con un volumen persistente. Su *healthcheck* ejecuta un `SELECT 1` real.
2. `api` espera a que SQL Server esté **saludable** (`depends_on: condition: service_healthy`), aplica las migraciones (crea la base y los almacenes) y queda escuchando en el puerto 8080.

Comandos útiles:

```bash
docker compose logs -f api                              # ver la consola de la API
docker compose exec api sh -c 'cat /app/logs/*.log'     # ver la bitácora de errores
docker compose down                                     # detener (conserva los datos)
docker compose down -v                                  # detener y borrar los volúmenes (datos y bitácora)
```

## 10. Ejecución local sin Docker

**Requisitos:**
- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).
- Una instancia de SQL Server: LocalDB, Express o Developer. En macOS y Linux, que no tienen LocalDB, se puede usar solo el contenedor de base de datos (`docker compose up -d sqlserver`) o cualquier SQL Server accesible por red.
- Para trabajar en un IDE: Visual Studio 2026, JetBrains Rider o VS Code con C# Dev Kit. Visual Studio 2022 no admite proyectos .NET 10.

Pasos:

```bash
# 1. Configurar la cadena de conexión (sección 8) si no se usa LocalDB.

# 2. Crear la base de datos con las migraciones
dotnet tool restore
dotnet ef database update --project src/PortalProveedores.Infrastructure --startup-project src/PortalProveedores.Api

# 3. Ejecutar la API
dotnet run --project src/PortalProveedores.Api --launch-profile http
```

- Swagger UI: **http://localhost:5081/swagger** (con el perfil `https`, también en https://localhost:7049/swagger).
- Desde Visual Studio: ejecutar `Update-Database` (sección 7) y luego iniciar el perfil `http` o `https`.
- El archivo `src/PortalProveedores.Api/PortalProveedores.Api.http` contiene solicitudes de ejemplo listas para ejecutar desde el IDE.

**Ejemplo en macOS o Linux con el SQL Server de Docker:**

```bash
cp .env.example .env                       # definir MSSQL_SA_PASSWORD
docker compose up -d sqlserver
export ConnectionStrings__PortalProveedores="Server=localhost,1433;Database=PortalProveedoresDb;User Id=sa;Password=<contraseña de .env>;TrustServerCertificate=True"
dotnet ef database update --project src/PortalProveedores.Infrastructure --startup-project src/PortalProveedores.Api
dotnet run --project src/PortalProveedores.Api --launch-profile http
```

## 11. Documentación de la API (Swagger)

El documento **OpenAPI 3.1** se genera con el paquete oficial `Microsoft.AspNetCore.OpenApi` a partir de los comentarios XML (en español) de los controladores y DTOs. **Swagger UI** lo presenta y permite probar cada endpoint con *Try it out*.

- Incluye la descripción de cada endpoint, los modelos de solicitud y respuesta, y los códigos de estado posibles (200, 201, 204, 400, 404, 409 y 500 con formato ProblemDetails).
- Está habilitado por configuración (`Swagger:Enabled`, verdadero por defecto) y no solo en desarrollo, para que también funcione en Docker.
- La raíz (`/`) redirige a `/swagger`.
- La API no requiere autenticación: el enunciado no la solicita.

## 12. Manejo de errores y bitácora

Todas las respuestas de error usan el estándar **ProblemDetails (RFC 9457)**, con `type`, `title`, `status`, `detail` y `traceId`:

| Situación | Código |
|---|---|
| Datos inválidos (validación) o JSON mal formado | **400**, con el detalle por campo en `errors` |
| Regla de negocio incumplida (artículo inexistente o dado de baja, almacén inexistente) | **400** |
| Recurso inexistente | **404** |
| `ItemCode` duplicado | **409** |
| Solicitud rechazada por el servidor web (p. ej. cuerpo demasiado grande) | Su código 4xx (p. ej. **413**) |
| Error inesperado | **500**, con un mensaje genérico; el detalle técnico solo va a la bitácora |

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "La solicitud contiene datos inválidos.",
  "status": 400,
  "errors": { "Quantity": ["La cantidad debe ser mayor a cero."] },
  "traceId": "00-…"
}
```

**Bitácora de errores:** se escribe en un archivo de texto (un archivo por día) con la **fecha**, el **tipo** y el **mensaje** del error. Los errores del cliente (4xx) quedan como `WRN`; los del servidor (5xx) como `ERR`, con la traza completa.

```text
2026-11-28 11:13:13.449 -07:00 [WRN] Tipo: BusinessRuleException | Mensaje: El artículo 'NOPE' no existe o fue dado de baja. | Solicitud: POST /api/stock-entries | Estado: 400
```

La ruta se configura en `ErrorLogging:FilePath`, ya sea en `appsettings.json` o con la variable `ErrorLogging__FilePath`. Por defecto es `logs/errores-.log`, relativa a la carpeta de la API; Serilog añade la fecha al nombre (`errores-20261128.log`).

## 13. Pruebas

```bash
dotnet test
```

- **Pruebas unitarias** (`tests/PortalProveedores.UnitTests`): regla del lote con todos sus casos límite, reloj de negocio (cambio de día entre UTC y Hermosillo), validadores y servicios con repositorios simulados.
- **Pruebas de integración** (`tests/PortalProveedores.IntegrationTests`): levantan la API completa con `WebApplicationFactory` contra un **SQL Server real** en un contenedor (Testcontainers), aplicando las migraciones reales. Cubren los endpoints, los códigos de error, la bitácora y la traducción de conflictos de unicidad. **Requieren Docker en ejecución.**

Para ejecutar solo las pruebas unitarias (sin Docker):

```bash
dotnet test tests/PortalProveedores.UnitTests
```

### Estilo de código e integración continua

El estilo se define en `.editorconfig` y se comprueba al compilar (`EnforceCodeStyleInBuild`), así que una infracción detiene `dotnet build`. Para revisar o aplicar el formato:

```bash
dotnet format --verify-no-changes   # solo verifica (es lo que ejecuta la integración continua)
dotnet format                       # corrige el formato
```

En cada *push* a `main` y en cada *pull request*, GitHub Actions ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) verifica el formato, compila, ejecuta las pruebas unitarias y de integración y construye la imagen de Docker.

## 14. Variables de entorno

Cualquier valor de `appsettings.json` puede sobrescribirse con una variable de entorno, usando `__` (doble guion bajo) como separador de secciones.

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `ConnectionStrings__PortalProveedores` | Cadena de conexión a SQL Server | LocalDB (ver la sección 8) |
| `Database__ApplyMigrationsOnStartup` | Aplica las migraciones al arrancar | `false` (`true` en Docker) |
| `ErrorLogging__FilePath` | Ruta del archivo de la bitácora de errores | `logs/errores-.log` |
| `BusinessTime__TimeZoneId` | Zona horaria (IANA) usada para la fecha del lote | `America/Hermosillo` |
| `Swagger__Enabled` | Publica OpenAPI y Swagger UI | `true` |
| `ASPNETCORE_ENVIRONMENT` | Entorno de ASP.NET Core | `Development` (perfiles locales), `Production` (Docker) |

Solo para Docker Compose (archivo `.env`, excluido de git; plantilla en `.env.example`):

| Variable | Descripción | Valor por defecto |
|---|---|---|
| `MSSQL_SA_PASSWORD` | Contraseña del usuario `sa` (obligatoria) | — |
| `API_PORT` | Puerto del anfitrión para la API | `8080` |
| `SQL_PORT` | Puerto del anfitrión para SQL Server | `1433` |

## 15. Decisiones de interpretación del enunciado

Donde el enunciado no es explícito, se adoptaron estas reglas:

| Tema | Decisión |
|---|---|
| Fecha del lote | Fecha del registro en la zona horaria del negocio (`America/Hermosillo`, configurable), no en UTC. Así, una entrada capturada a las 17:00 en Hermosillo no queda con la fecha del día siguiente. Las marcas de tiempo se guardan en UTC. |
| TAG | Se recortan los espacios de los extremos; un TAG con solo espacios equivale a no tener TAG. Solo se aceptan letras ASCII y dígitos, con un máximo de 50 caracteres; se conservan mayúsculas y minúsculas. |
| Reutilizar códigos | Un `ItemCode` no puede reutilizarse aunque el artículo esté dado de baja (409), para no mezclar su historial de entradas. |
| Entradas sobre bajas | No se permiten entradas de artículos dados de baja (400). |
| Unicidad del lote | El lote **no** es único: agrupa las entradas del mismo almacén, día y sufijo de TAG. |
| ItemCode inmutable | `PUT` modifica solo el nombre, la descripción y el precio. |
| Rangos | `Quantity > 0` y `UnitPrice >= 0`, ambos con hasta 4 decimales. `Description` es opcional. |
| Mayúsculas y minúsculas | Los códigos se comparan sin distinguir mayúsculas y minúsculas, por la intercalación predeterminada de SQL Server: `art-001` y `ART-001` son el mismo código. |

## 16. Solución de problemas

| Problema | Solución |
|---|---|
| `docker compose up` falla con *"Defina MSSQL_SA_PASSWORD…"* | Falta el archivo `.env`: copie `.env.example` y defina la contraseña. |
| SQL Server se detiene al arrancar | La contraseña no cumple la política de complejidad (mín. 8 caracteres; mayúsculas, minúsculas, dígitos y símbolos) o Docker tiene menos de 2 GB de memoria. Revise con `docker compose logs sqlserver`. |
| En Mac con Apple Silicon SQL Server tarda en arrancar | La imagen solo existe para amd64 y se ejecuta con emulación (Rosetta). Es normal; el *healthcheck* espera a que esté listo. |
| Puerto 8080 o 1433 ocupado | Cambie `API_PORT` o `SQL_PORT` en `.env`. |
| *"No se configuró la cadena de conexión…"* | Defina `ConnectionStrings:PortalProveedores` (sección 8). |
| LocalDB no existe (macOS o Linux) | LocalDB solo existe en Windows: use otra instancia y la variable `ConnectionStrings__PortalProveedores`. |
| `dotnet ef migrations remove` intenta conectarse a LocalDB | El comando consulta la base de datos: defina antes la variable de la cadena de conexión. |
| Error de certificado al conectar (*"certificate chain…not trusted"*) | Agregue `TrustServerCertificate=True` a la cadena de conexión (solo en desarrollo). |
| `Update-Database` no encuentra el `DbContext` | Seleccione `PortalProveedores.Api` como proyecto de inicio y `PortalProveedores.Infrastructure` como proyecto predeterminado en la consola. |
| Las pruebas de integración fallan al iniciar | Requieren Docker en ejecución (Testcontainers crea un SQL Server temporal). |
| No se crea el archivo de bitácora | Solo se escriben advertencias y errores: provoque uno (p. ej. `GET /api/items/999`) y revise la ruta de `ErrorLogging:FilePath`. |
