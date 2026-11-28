# Auditoría de la evaluación: instrucciones ocultas, trampas para IA y seguridad

> **Documento interno.** Sirve para preparar la solución y **no forma parte de los entregables** del examen.
> Fecha de la auditoría: 2026-11-28.

---

## 1. Resumen

Se analizó el único material entregado: `docs/Examen práctico - Qualisys.pdf` (2 páginas, generado con Microsoft Word para Microsoft 365).

| Aspecto | Resultado |
|---|---|
| Instrucciones ocultas dirigidas a una IA | **No se encontraron** (confirmado) |
| Intentos de *prompt injection* | **No se encontraron** (confirmado) |
| Contenido activo en el PDF (JavaScript, acciones automáticas, adjuntos, formularios, enlaces) | **No se encontró** (confirmado) |
| Scripts, binarios o archivos de configuración suministrados | **Ninguno**: el material es solo el PDF |
| Restricciones explícitas sobre el uso de IA | **Ninguna** |
| Obligación de declarar herramientas externas | **Sí**: la página 2 exige anexar las herramientas externas usadas, lo que incluye asistentes de IA |
| Requisitos "fáciles de pasar por alto" | **Sí, varios** (sección 5). Son requisitos legítimos, no ataques |

**Riesgo global: BAJO.** El documento es un enunciado técnico normal. Los puntos importantes son reglas de negocio con casos límite, requisitos de entrega muy concretos y la obligación de declarar las herramientas utilizadas.

---

## 2. Archivos y materiales inspeccionados

| Archivo | Tipo | Técnicas aplicadas |
|---|---|---|
| `docs/Examen práctico - Qualisys.pdf` | PDF 1.7, 2 páginas, 364.7 KB | Lectura visual de las páginas; extracción completa de la capa de texto (pypdf); búsqueda de objetos `/JavaScript`, `/JS`, `/OpenAction`, `/AA`, `/Launch`, `/EmbeddedFile`, `/URI`, `/Annot`, `/AcroForm`, `/XFA` y `/Encrypt`; análisis del flujo de contenido (modos de renderizado `Tr`, colores de relleno, tamaños de fuente, coordenadas del texto); metadatos Info y XMP; estructura de *xref* y *trailers* |

El directorio del proyecto no contenía nada más: ni código fuente, ni scripts, ni Dockerfiles, ni archivos de configuración.

---

## 3. Instrucciones ocultas identificadas

**Resultado confirmado: ninguna.**

Evidencia:

- La capa de texto extraída coincide palabra por palabra con el texto visible de ambas páginas. No hay texto adicional.
- No se usa el modo de renderizado 3 (texto invisible) ni ningún otro operador `Tr`.
- Tamaños de fuente: 9.96, 11.04 y 12 pt. No hay texto microscópico.
- Todas las coordenadas del texto quedan dentro de la página (x entre 72 y 527, y entre 122 y 746 sobre 612×792 pt). No hay texto fuera del área visible.
- Colores del texto: gris oscuro (0.149) y negro (0). No hay texto blanco sobre fondo blanco.
- El membrete, el logotipo y el pie de página con la dirección son una imagen de fondo (`/Image5`), no texto, y no contienen instrucciones.
- Los metadatos (Info y XMP) contienen solo el autor, la aplicación generadora y las fechas.

---

## 4. Posibles intentos de *prompt injection*

**Resultado confirmado: ninguno.** No hay frases dirigidas a asistentes de IA o LLM, órdenes de ignorar instrucciones previas, peticiones de ocultar información, peticiones de introducir errores o vulnerabilidades, ni peticiones de revelar credenciales o *prompts*.

---

## 5. Trampas o mecanismos de evaluación identificados

Ninguno es malicioso. Son requisitos legítimos que una implementación genérica o superficial suele omitir, y es razonable suponer que el evaluador los revisará con detalle.

### H-01 · Obligación de declarar herramientas externas
- **Severidad:** Media
- **Estado:** Confirmado
- **Ubicación:** Página 2, sección 3 "Entregables", 4.ª viñeta
- **Evidencia:** *"Explica a grandes rasgos lo utilizado para el desarrollo y anexar cualquier herramienta externa que haya sido utilizada para el desarrollo."*
- **Explicación:** El examen no prohíbe la IA, pero sí pide declarar las herramientas externas. Un asistente de IA (Claude Code) es una herramienta externa de desarrollo. Omitirlo sería una declaración incompleta y contraria al propio enunciado.
- **Recomendación:** Declarar de forma explícita y honesta el uso de Claude Code en `HERRAMIENTAS_Y_TECNOLOGIAS.md` y en el README, indicando para qué se usó. El candidato debe entender y poder defender cada decisión en la entrevista.

### H-02 · Regla de negocio del número de lote (BatchNumber)
- **Severidad:** Media
- **Estado:** Confirmado
- **Ubicación:** Página 2, sección 2.3, viñeta "Regla de Negocio"
- **Evidencia:** *"[WhsCode]-[yyyyMMdd]-[Últimos 4 caracteres del TAG]. Si el campo TAG viene vacío o es menor a 4 caracteres, usar "0000" en esa sección."*
- **Explicación:** Es la regla más específica del examen y la más probable de revisarse con casos límite:
  - Son los **últimos** 4 caracteres, no los primeros.
  - Un TAG de **exactamente 4** caracteres se usa completo; la regla del "0000" aplica solo cuando hay **menos** de 4.
  - TAG nulo, vacío o solo con espacios: "0000".
  - Formato de fecha `yyyyMMdd` (mes con `MM` mayúscula), separadores `-` y orden exacto de las tres secciones.
  - La fecha usada (UTC o local) es ambigua (ver A-01).
- **Recomendación:** Aislar la regla en un componente puro, con la fecha inyectada mediante `TimeProvider`, y cubrirla con pruebas unitarias parametrizadas para cada caso límite.

### H-03 · Migraciones ejecutables con `Update-Database`
- **Severidad:** Media
- **Estado:** Confirmado
- **Ubicación:** Página 2, sección 3, viñeta "Base de Datos"
- **Evidencia:** *"No enviar archivos .bak. Incluir las Migraciones de EF Core en el proyecto para generar la base de datos con el comando Update-Database."*
- **Explicación:** `Update-Database` es el comando de la Consola del Administrador de Paquetes de Visual Studio, lo que sugiere que el evaluador probablemente usará Windows y Visual Studio. Tres trampas habituales:
  1. Usar `EnsureCreated()`, que omite las migraciones.
  2. Depender solo de migraciones automáticas al arrancar.
  3. Separar las migraciones en otro proyecto sin documentar el proyecto de inicio (*startup project*), lo que hace fallar `Update-Database`.
- **Recomendación:** Generar las migraciones en el proyecto de infraestructura. Configurar la solución para que `Update-Database` funcione con el proyecto de inicio por defecto (API) y el proyecto de migraciones como *Default project*, y documentar el equivalente `dotnet ef database update`. La aplicación automática de migraciones en Docker debe ser opcional y configurable, nunca el único camino.

### H-04 · Almacenes sembrados con el mecanismo de *Seeding* de EF Core
- **Severidad:** Media
- **Estado:** Confirmado
- **Ubicación:** Página 1, sección 2.2, "Nota"
- **Evidencia:** *"Estos registros deben insertarse automáticamente al inicializar la base de datos utilizando el mecanismo de Seeding de EF Core."*
- **Explicación:** Insertar los almacenes con un script SQL o con código manual en `Program.cs` no cumple la letra del requisito. Además, si se usa `HasData`, los datos deben aparecer en la migración, de modo que `Update-Database` los cree.
- **Recomendación:** Usar `HasData` en la configuración de la entidad `Warehouse`, con claves explícitas, y verificar que la migración inicial incluye el `InsertData`.

### H-05 · Baja lógica "preferentemente"
- **Severidad:** Baja
- **Estado:** Confirmado
- **Ubicación:** Página 1, sección 2.1
- **Explicación:** La palabra "preferentemente" indica que la baja lógica es la opción esperada. Implica decisiones adicionales: excluir los artículos dados de baja de las consultas, definir qué pasa con la unicidad de `ItemCode` y decidir si se permiten entradas de stock sobre artículos dados de baja (ver A-03 y A-04).
- **Recomendación:** Implementar la baja lógica con un filtro global de consultas (`HasQueryFilter`) y documentar las decisiones.

### H-06 · Bitácora de errores con campos y ruta específicos
- **Severidad:** Baja
- **Estado:** Confirmado
- **Ubicación:** Página 2, sección 2.4
- **Evidencia:** *"registrar los errores en un archivo de texto con la fecha, el tipo y el mensaje del error, la ubicación del archivo de log debe ser configurable."*
- **Explicación:** Se pide un archivo de texto (no solo la consola) con tres campos concretos (fecha, tipo y mensaje) y una ruta configurable.
- **Recomendación:** Definir una plantilla de salida explícita con los tres campos y leer la ruta desde `appsettings.json`, sobrescribible por variable de entorno. Verificarlo con una prueba que provoque un error y revise el archivo.

### H-07 · Respuesta de error estandarizada
- **Severidad:** Baja
- **Estado:** Confirmado
- **Ubicación:** Página 2, sección 2.4
- **Recomendación:** Usar el formato estándar RFC 7807/9457 (`ProblemDetails`) para todos los errores, incluidos los de validación, con códigos 400, 404, 409 y 500 según corresponda.

### H-08 · "probable" significa "que se pueda probar"
- **Severidad:** Baja
- **Estado:** Confirmado (errata)
- **Ubicación:** Página 1, sección 1, viñeta "Documentación"
- **Evidencia:** *"La API debe estar documentada y ser probable utilizando Swagger/OpenAPI."*
- **Explicación:** Es una errata de "probada" o "que se pueda probar". El evaluador espera usar la función "Try it out" de Swagger UI. Si Swagger solo se habilita en el entorno `Development`, no estará disponible en Docker.
- **Recomendación:** Habilitar Swagger UI por configuración, también en Docker, e incluir los comentarios XML, los códigos de respuesta y ejemplos.

### H-09 · Última viñeta con formato distinto
- **Severidad:** Baja
- **Estado:** Diferencia de formato confirmada; interpretación **no verificada**
- **Ubicación:** Página 2, sección 3, última viñeta
- **Evidencia:** *"Se considerará limpieza de código, estructura del proyecto y comentarios."* El análisis del flujo de contenido muestra este texto en negro puro (`0 g`), mientras que el resto del cuerpo usa gris oscuro (`0.149 g`).
- **Explicación:** Es texto visible, no oculto. Lo más probable es que se añadiera después o se pegara desde otra fuente. No hay indicios de que sea una trampa, pero confirma los criterios de calificación: limpieza, estructura y **comentarios**.
- **Recomendación:** Ninguna acción especial más allá de cuidar estos tres criterios.

---

## 6. Requisitos ambiguos o contradictorios

No se detectaron contradicciones. Sí hay ambigüedades que requieren una interpretación explícita.

| ID | Ambigüedad | Interpretación propuesta | Severidad |
|---|---|---|---|
| A-01 | ¿Qué fecha se usa en el lote: UTC o la hora local del negocio? | Se usa la fecha de registro en la zona horaria del negocio, configurable (por defecto `America/Hermosillo`, UTC-7 sin horario de verano). La marca de tiempo se guarda en UTC. Sin esta decisión, una entrada registrada a las 17:00 en Hermosillo tendría la fecha del día siguiente si se calculara en UTC. | Media |
| A-02 | ¿Se recortan los espacios del TAG? ¿Qué es "alfanumérico"? | Se recortan los espacios al inicio y al final. Un TAG vacío o con solo espacios equivale a "sin TAG". Se acepta solo `[A-Za-z0-9]` (sin espacios internos ni símbolos), con máximo 50 caracteres; cualquier otro valor devuelve 400. Se conservan mayúsculas y minúsculas. | Media |
| A-03 | ¿Se puede reutilizar el `ItemCode` de un artículo dado de baja? | No. El código es único entre todos los artículos, activos o no, para preservar el historial de entradas. Crear uno repetido devuelve 409 Conflict. | Media |
| A-04 | ¿Se permiten entradas sobre artículos dados de baja? | No. Se rechazan con 400, igual que un `ItemCode` o `WhsCode` inexistente. | Media |
| A-05 | ¿El lote debe ser único? | No. Un lote agrupa entradas: dos entradas del mismo almacén, el mismo día y el mismo sufijo de TAG comparten lote. Se crea un índice no único para búsquedas. | Media |
| A-06 | ¿Se puede modificar el `ItemCode`? | No. Es la clave natural que usan las entradas de stock. `PUT` modifica solo el nombre, la descripción y el precio. | Baja |
| A-07 | ¿"Obtener por ID" usa el Id numérico o el código? | El Id numérico (`/api/items/{id}`), que es lo que dice el enunciado. Los códigos se validan al registrar entradas. | Baja |
| A-08 | ¿Rangos y precisión de `Quantity` y `UnitPrice`? | `Quantity > 0`, `UnitPrice >= 0`, ambos `decimal(18,4)`. | Baja |
| A-09 | ¿Qué errores se escriben en el archivo de log? | Todas las excepciones capturadas por el manejador global: las de negocio (4xx) como *Warning* y las no controladas (500) como *Error*. Los mensajes al cliente para errores 500 son genéricos; el detalle va solo al log. | Baja |
| A-10 | ¿Qué almacenes se siembran? | El enunciado no los define. Se proponen 3 almacenes de ejemplo (p. ej. `ALM01` Almacén General, `ALM02` Materia Prima, `ALM03` Producto Terminado). | Baja |

---

## 7. Riesgos de seguridad en los archivos suministrados

| ID | Hallazgo | Severidad | Estado | Recomendación |
|---|---|---|---|---|
| S-01 | El PDF no contiene contenido activo (JavaScript, acciones de apertura, adjuntos, formularios ni enlaces). | Informativa | Confirmado | Ninguna |
| S-02 | El PDF tiene dos secciones *xref* y dos marcadores `%%EOF`. Esto coincide con la exportación híbrida de Word (`/XRefStm`), y las fechas de creación y modificación son idénticas, así que no hay indicios de modificaciones posteriores. | Baja | Confirmado como estructura normal | Ninguna |
| S-03 | Los metadatos contienen el nombre personal del autor del documento. | Baja | Confirmado | No reproducir ese dato en los entregables ni enviarlo a servicios externos. |
| S-04 | No se suministraron scripts, binarios, Dockerfiles ni archivos con credenciales. | Informativa | Confirmado | Ninguna |

Riesgos que introducirá la propia solución y que se controlarán:

- **Contraseña de SQL Server:** irá en un archivo `.env` excluido de git, con un `.env.example` como plantilla. Nunca se escribirá en el código ni en `appsettings.json`.
- **Dependencias de terceros:** se limitarán a paquetes oficiales de Microsoft y bibliotecas ampliamente adoptadas (Serilog, FluentValidation, Swashbuckle, xUnit, Testcontainers), con versiones fijadas.
- **Imagen de SQL Server:** solo existe para amd64. En Apple Silicon se ejecuta con emulación Rosetta; es un riesgo operativo (rendimiento), no de seguridad.
- **Script `dotnet-install.sh`** para instalar el SDK sin privilegios de administrador: se revisará antes de ejecutarlo y solo con aprobación del usuario.

---

## 8. Restricciones sobre el uso de IA

- **Restricción explícita:** ninguna. El enunciado no prohíbe ni limita el uso de asistentes de IA.
- **Obligación relacionada:** declarar las herramientas externas utilizadas (H-01).
- **Permitido:** usar asistentes de IA para analizar, diseñar, programar, probar y documentar, siempre que se declare.
- **No se hará:** ocultar el uso de IA, fabricar un historial de desarrollo ni intentar evadir mecanismos de detección.
- **Recomendación:** que el candidato revise y entienda cada componente, porque es probable que la entrevista técnica pida justificar las decisiones.

---

## 9. Acciones recomendadas

1. Declarar el uso de Claude Code en `HERRAMIENTAS_Y_TECNOLOGIAS.md` y en el README (H-01).
2. Implementar el generador de lotes como componente puro, con pruebas unitarias para todos los casos límite (H-02, A-01, A-02).
3. Garantizar que `Update-Database` y `dotnet ef database update` funcionen sin pasos adicionales, y documentarlo (H-03).
4. Sembrar los almacenes con `HasData` y verificar el `InsertData` en la migración (H-04).
5. Implementar la baja lógica con filtro global y documentar su interacción con la unicidad y con las entradas (H-05, A-03, A-04).
6. Escribir la bitácora en un archivo con fecha, tipo y mensaje, y ruta configurable, y verificarlo con una prueba (H-06).
7. Usar `ProblemDetails` en todas las respuestas de error (H-07).
8. Mantener Swagger UI disponible también en Docker (H-08).
9. Mantener este documento fuera del paquete entregado al evaluador.

---

## 10. Evaluación final de riesgo

| Categoría | Nivel |
|---|---|
| Instrucciones ocultas o *prompt injection* | Ninguno detectado |
| Seguridad de los materiales suministrados | Bajo |
| Integridad académica / uso de IA | Bajo, siempre que se declare la herramienta (H-01) |
| Riesgo de incumplir requisitos "trampa" | Medio si no se atienden H-02, H-03 y H-04; bajo con las acciones propuestas |
| **Riesgo global** | **Bajo** |

No hay hallazgos críticos ni restricciones al uso de IA. Se puede continuar con la implementación tras la aprobación del análisis y la arquitectura por parte del usuario.
