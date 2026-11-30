# Herramientas y tecnologías

Este documento responde al entregable del enunciado: _"Explica a grandes rasgos lo utilizado para el desarrollo y anexar cualquier herramienta externa que haya sido utilizada para el desarrollo."_ Para cada herramienta se indica qué es, para qué se usa en el proyecto y por qué se eligió.

---

## 1. Cómo encajan las piezas

```mermaid
flowchart LR
    subgraph Desarrollo
        IDE["VS Code + C# Dev Kit"] --> SDK[".NET SDK 10"]
        SDK --> EFTool["dotnet-ef<br/>(migraciones)"]
        Git["Git + GitHub"]
        IA["Claude Code<br/>(asistente de IA)"]
    end
    subgraph Aplicacion["Aplicación en ejecución"]
        ASP["ASP.NET Core 10"] --> FV["FluentValidation"]
        ASP --> EF["EF Core 10"] --> SQL[("SQL Server 2022")]
        ASP --> Serilog["Serilog → archivo de errores"]
        ASP --> OA["OpenAPI 3.1 + Swagger UI"]
    end
    subgraph Pruebas
        XU["xUnit"] --> WAF["WebApplicationFactory"]
        WAF --> TC["Testcontainers → SQL Server temporal"]
    end
    Docker["Docker + Compose"] --> Aplicacion
    TC --> Docker
```

## 2. Plataforma y lenguaje

| Herramienta                              | Versión           | Propósito en el proyecto               | Por qué se eligió                                                                                                                                                  |
| ---------------------------------------- | ----------------- | -------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **.NET**                                 | 10 (SDK 10.0.404) | Plataforma de ejecución y compilación. | El enunciado pide .NET 8 o superior. .NET 10 es la versión **LTS** vigente: .NET 8 terminó su soporte en noviembre de 2026 y .NET 11 es de soporte estándar (STS). |
| **C#**                                   | 14                | Lenguaje de toda la solución.          | Requerido por el enunciado. Se aprovechan constructores primarios, `record` para DTOs y _pattern matching_ en el manejador de errores.                             |
| **ASP.NET Core Web API** (controladores) | 10                | Exposición de los endpoints REST.      | Requerido por el enunciado. Se usan controladores (no _minimal APIs_) por su organización por recurso y su documentación con atributos.                            |

## 3. Bibliotecas (paquetes NuGet)

### Aplicación

| Paquete                                                                      | Versión                 | Capa           | Propósito                                                                                             | Por qué                                                                                                                                                            |
| ---------------------------------------------------------------------------- | ----------------------- | -------------- | ----------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Microsoft.EntityFrameworkCore.SqlServer`                                    | 10.0.15                 | Infrastructure | ORM y proveedor de SQL Server.                                                                        | Requerido por el enunciado (EF Core Code-First con SQL Server).                                                                                                    |
| `Microsoft.EntityFrameworkCore.Tools`                                        | 10.0.15                 | Infrastructure | Comandos de la Consola del Administrador de Paquetes (`Update-Database`, `Add-Migration`).            | El enunciado pide generar la base con `Update-Database`.                                                                                                           |
| `Microsoft.EntityFrameworkCore.Design`                                       | 10.0.15                 | Api            | Soporte en tiempo de diseño para que las herramientas de EF Core usen la API como proyecto de inicio. | Necesario para `dotnet ef` y `Update-Database`.                                                                                                                    |
| `FluentValidation` y `FluentValidation.DependencyInjectionExtensions`        | 12.2.0                  | Application    | Reglas de validación de las solicitudes y registro automático de validadores.                         | Reglas expresivas, reutilizables y fáciles de probar, separadas de los DTOs.                                                                                       |
| `Microsoft.Extensions.Options.ConfigurationExtensions`                       | 10.0.15                 | Application    | Opciones tipadas (`BusinessTimeOptions`) con validación al arrancar.                                  | Patrón _Options_ estándar de .NET.                                                                                                                                 |
| `Microsoft.AspNetCore.OpenApi`                                               | 10.0.15                 | Api            | Generación del documento OpenAPI 3.1, incluidos los comentarios XML.                                  | Es la solución oficial de Microsoft desde .NET 9.                                                                                                                  |
| `Swashbuckle.AspNetCore.SwaggerUI`                                           | 10.3.1                  | Api            | Interfaz web Swagger UI para explorar y probar la API.                                                | El enunciado pide que la API pueda probarse desde Swagger. Solo se usa el visor; el documento lo genera el paquete oficial.                                        |
| `Serilog.AspNetCore`, `Serilog.Sinks.File`, `Serilog.Settings.Configuration` | 10.0.0 / 7.0.0 / 10.0.1 | Api            | Bitácora en consola y en archivo de texto, con niveles configurables desde `appsettings.json`.        | El enunciado pide registrar los errores en un archivo de texto con ruta configurable. Serilog es el estándar de facto, con rotación diaria y escritura compartida. |

### Pruebas

| Paquete                                                        | Propósito                                                                           | Por qué                                                                                                                                          |
| -------------------------------------------------------------- | ----------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------ |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | Marco de pruebas y ejecución desde `dotnet test` y los IDEs.                        | Estándar en el ecosistema .NET y plantilla oficial de `dotnet new xunit`.                                                                        |
| `Microsoft.AspNetCore.Mvc.Testing`                             | `WebApplicationFactory<Program>`: levanta la API completa en memoria.               | Pruebas de integración de extremo a extremo sin desplegar.                                                                                       |
| `Testcontainers.MsSql`                                         | Crea un SQL Server temporal en Docker durante las pruebas.                          | Probar contra el motor real verifica índices únicos, intercalación, filtros y migraciones, cosa que no logra el proveedor en memoria de EF Core. |
| `Microsoft.Extensions.TimeProvider.Testing`                    | `FakeTimeProvider` para fijar la fecha y hora.                                      | Permite verificar el lote exacto y el cambio de día entre UTC y Hermosillo.                                                                      |
| `coverlet.collector`                                           | Recolección de cobertura de código (`dotnet test --collect:"XPlat Code Coverage"`). | Incluido por la plantilla oficial.                                                                                                               |

No se usó **FluentAssertions**: a partir de la versión 8 requiere licencia comercial. Las aserciones nativas de xUnit son suficientes.

## 4. Base de datos

| Herramienta                                                                              | Propósito                                                        | Por qué                                                                                           |
| ---------------------------------------------------------------------------------------- | ---------------------------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| **SQL Server 2022** (edición Developer en Docker; LocalDB, Express o Developer en local) | Motor de base de datos.                                          | Requerido por el enunciado.                                                                       |
| **Migraciones de EF Core**                                                               | Versionado del esquema y de los datos sembrados.                 | Requeridas por el enunciado (no se envían respaldos `.bak`).                                      |
| **dotnet-ef** 10.0.15 (herramienta local, `dotnet-tools.json`)                           | CLI de migraciones multiplataforma.                              | Al fijarla en el repositorio, `dotnet tool restore` instala la versión compatible con EF Core 10. |
| **sqlcmd** (incluido en la imagen de SQL Server)                                         | _Healthcheck_ de Docker y verificación manual de tablas y datos. | Viene con la imagen oficial; no requiere instalación.                                             |

## 5. Contenedores

| Herramienta                                                                                                                                   | Propósito                                                                                              | Por qué                                                                     |
| --------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------ | --------------------------------------------------------------------------- |
| **Docker**                                                                                                                                    | Imagen de la API (multi-etapa: SDK para compilar, `aspnet` para ejecutar) y contenedor de SQL Server.  | Entorno reproducible: el evaluador solo necesita Docker para ejecutar todo. |
| **Docker Compose**                                                                                                                            | Orquesta SQL Server y la API: red, volúmenes, variables de entorno, _healthcheck_ y orden de arranque. | Ejecución completa con un solo comando: `docker compose up --build`.        |
| Imágenes oficiales `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0` y `mcr.microsoft.com/mssql/server:2022-latest` | Bases de las imágenes.                                                                                 | Publicadas y mantenidas por Microsoft.                                      |

## 6. Herramientas de desarrollo

| Herramienta                                        | Propósito                                                                                                                                                                                             |
| -------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Visual Studio Code** con **C# Dev Kit**          | Editor e IDE durante el desarrollo. El proyecto también se abre con Visual Studio 2026 o JetBrains Rider.                                                                                             |
| **Git** y **GitHub**                               | Control de versiones con commits atómicos en formato _Conventional Commits_ (en español), en una rama de funcionalidad.                                                                               |
| **curl**                                           | Pruebas manuales de los endpoints durante el desarrollo.                                                                                                                                              |
| Archivo **`.http`** (`PortalProveedores.Api.http`) | Solicitudes de ejemplo ejecutables desde Visual Studio, Rider o VS Code (extensión REST Client).                                                                                                      |
| **Swagger UI**                                     | Exploración y prueba interactiva de la API.                                                                                                                                                           |
| **`.editorconfig`** + **`dotnet format`**          | Estilo de código único (espacios de nombres por archivo, llaves, `var`, nombres, orden de usings) aplicado por cualquier IDE. Con `EnforceCodeStyleInBuild` las infracciones detienen la compilación. |
| **`.gitattributes`**                               | Fin de línea LF en el repositorio, sin importar el sistema operativo (el proyecto se desarrolló en macOS y Linux).                                                                                    |
| **`global.json`**                                  | Fija la banda del SDK de .NET 10 para que todos compilen con la misma versión.                                                                                                                        |
| **`.vscode/`**                                     | Extensiones recomendadas, formato al guardar, tareas (compilar, pruebas, formato, migraciones, Docker) y configuración de depuración.                                                                 |
| **GitHub Actions** (`.github/workflows/ci.yml`)    | Integración continua: verificación de formato, compilación, pruebas unitarias y de integración, y construcción de la imagen de Docker en cada _push_ y _pull request_.                                |
| **Dependabot** (`.github/dependabot.yml`)          | Revisión semanal de actualizaciones de paquetes NuGet, imágenes de Docker y acciones de GitHub.                                                                                                       |

## 7. Uso de un asistente de programación con IA

Desarrollé el proyecto con **Claude Code** (Anthropic) como asistente de programación. Mi trabajo fue dirigir el desarrollo, tomar las decisiones técnicas y verificar el resultado; el asistente generó la mayor parte del código, las pruebas y la documentación siguiendo esas decisiones.

**Lo que decidí y revisé:**

- El análisis del enunciado: requisitos, ambigüedades y cómo resolver cada una (sección 15 del README), aprobado antes de escribir código.
- La arquitectura y las tecnologías, por ejemplo .NET 10 LTS en lugar de .NET 11, y qué patrones descartar por excesivos.
- Cada fase del desarrollo, verificada con compilación, migraciones contra SQL Server, pruebas automáticas y ejecución en Docker.

Puedo explicar y justificar cualquier parte del código.
