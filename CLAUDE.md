# CLAUDE.md

Guía para Claude Code en este repositorio. `AGENTS.md` contiene la política completa (estilo,
pruebas, seguridad). Este archivo es la orientación rápida y las reglas fáciles de violar sin querer.

## Qué es

ZENTRI RAD es un sistema de información radiológica (RIS): solicitudes de estudio, lista de trabajo
(MWL) hacia los equipos, recepción y vínculo de estudios, informes radiológicos, administración de
usuarios y auditoría. Se integra con un PACS **dcm4chee-arc-light**.

Es un producto comercial. Textos de UI, bitácoras y la mayoría de los comentarios van en **español**;
los identificadores de código van en **inglés**. Mantén esa división.

Stack: .NET 11, PostgreSQL 17.4 + EF Core 11 (Npgsql), Keycloak, Blazor WebAssembly y .NET Aspire.
Los paquetes EF, el proveedor Npgsql y `dotnet-ef` van en la misma versión.

> Estado: existe el esqueleto y un primer vertical (listados de ToDo: `TodoLists`) de punta a punta
> (API, EF, Keycloak UMA, WebUI, pruebas). Dominio radiológico y dcm4chee aún no están implementados:
> verifica que exista lo que uses y no inventes lo que falte.

## Arquitectura

```
zentri-rad.AppHost/           Orquestación Aspire (AddDotnetProject, sin tipos Projects.*)
zentri-rad.ServiceDefaults/   telemetría, health y resiliencia compartidas
src/Backend/
  ZentriRad.Domain/           entidades y enums
  ZentriRad.Application/      Common/{Interfaces,Exceptions,Models,Time,Validation}
                              Features/<Feature>/{Services,Dtos,Validation,Models}
  ZentriRad.Infrastructure/   DbContext, Data/{Configurations,Migrations}, (futuro) Dcm4chee/
  ZentriRad.Api/              Endpoints/<Grupo>.cs, wwwroot/api/specification.json
src/Frontend/ZentriRad.WebUI/
  ZentriRad.WebUI/            host: sirve el shell sin autenticar y expone /client-settings
  ZentriRad.WebUI.Client/     la app: Routes, Layout, Pages, Authentication, Authorization,
                              Features/<Feature>/{Pages,Components,Models}, Api/Generated
src/Tools/Keycloak/           Config-ZentriRad.ps1, KeycloakAdmin.psm1, ZentriRadProfiles.json (matriz)
scripts/                      Ensure-ZentriRadDatabase.ps1
tests/Backend/ZentriRad.Application.FunctionalTests   funcional + contrato OpenAPI + matriz de acceso
tests/Frontend/ZentriRad.WebUI.Tests                  bUnit
docs/                         planes, bitacora, api
```

La solución es `zentri-rad.slnx`. `Routes.razor` y el layout viven en el **Client** (con
`InteractiveWebAssembly` sin prerender, `AuthorizeRouteView` debe estar en el WASM); el host solo
conserva `Error.razor`.

**Basada en servicios, sin CQRS.** Los endpoints llaman directamente a interfaces de servicio de
Application. No hay MediatR, ni AutoMapper, ni un repositorio por entidad. Los DTOs se proyectan con
LINQ explícito (`.Select(x => new FooDto { ... })`). Pagina con `PaginatedListAsync`.

### Agregar una funcionalidad de backend

1. Entidad en `Domain`, configuración EF en `Infrastructure/Data/Configurations`, `DbSet` en el
   `DbContext` y en su interfaz.
2. Interfaz `I<Nombre>Service` en `Application/Common/Interfaces`, implementación en
   `Features/<Feature>/Services`, DTOs y validadores FluentValidation (se invocan dentro del
   servicio, no como pipeline).
3. Registrar el servicio `Scoped` en `Application/DependencyInjection.cs`.
4. Grupo de endpoints: clase en `Api/Endpoints` que deriva de la base común. La ruta sale del
   **nombre de la clase** y el **nombre del método** es el operationId de OpenAPI; renombrar
   cualquiera es un cambio de contrato público.
5. Protege cada ruta con `.RequireProtectedResource("<recurso>", "<scope>")` (Keycloak UMA). Los
   handlers son `private static` y delegan al servicio. Todo par nuevo va a la matriz de permisos.
6. Migración, luego regenera el cliente de API.
7. Documenta el endpoint (XML `<summary>`/`<remarks>` en el handler) y regenera `docs/api`.

Si un servicio crece, pártelo en clases parciales por responsabilidad (`XService.Create.cs`,
`XService.Read.cs`) en vez de agrandar un archivo.

## Reglas transversales

- **Errores:** lanza las excepciones de Application (`ValidationException`, `NotFoundException`,
  `ForbiddenAccessException`, `IntegrationConflictException`); un handler central las mapea a
  ProblemDetails. No fijes códigos de estado a mano en los endpoints.
- **Tiempo:** inyecta `TimeProvider`; nunca `DateTime.Now`. Los límites de día clínico pasan por
  `ClinicalCalendar` (America/Santiago, seguro ante cambio de horario).
- **Concurrencia e idempotencia:** las escrituras compuestas toman `IApplicationLock.LockAsync(key)`
  dentro de una transacción. Las creaciones son idempotentes con el header `Idempotency-Key` (GUID):
  misma clave y mismo cuerpo devuelve el id original; misma clave y distinto cuerpo es 400.
  (Aún no implementado: `TodoLists` no usa `Idempotency-Key` todavía.)
- **Permisos:** viven solo en `src/Tools/Keycloak/ZentriRadProfiles.json`, aplicado con
  `Config-ZentriRad.ps1 -Apply` (roles con prefijo `zentrirad-`). Nunca los edites en la consola ni en el realm exportado. El test de matriz de
  acceso falla si un endpoint no está en la matriz.
- **Secretos:** user secrets o variables de entorno; nunca en `appsettings*.json`.

## Integración con dcm4chee-arc-light

- **dcm4chee es la fuente de verdad de las imágenes.** Aquí solo se guardan metadatos de flujo:
  solicitud, `StudyInstanceUID`, estado, informe, asignación y auditoría. **Nunca pixel data.**
- Toda la integración vive tras una capa anticorrupción: interfaces en
  `Application/Common/Interfaces` (p. ej. `IPacsClient`, `IWorklistPublisher`) e implementación en
  `Infrastructure/Dcm4chee` con `HttpClient` tipado y la resiliencia de ServiceDefaults. Los tests
  usan un fake o un contenedor de dcm4chee, **nunca el PACS real**.
- Protocolos: DICOMweb (QIDO-RS, WADO-RS, STOW-RS) para consultar y recuperar. La llegada de
  estudios se detecta por MPPS o notificación del arc, con polling idempotente de respaldo.
- **Por definir (pregunta antes de decidir):**
  - Autenticación hacia dcm4chee. Se pidió "API key", pero dcm4chee usa Keycloak/OIDC con bearer. La
    opción preferida es un client de Keycloak con client credentials; una API key real iría en un
    reverse proxy delante del arc.
  - Publicación de MWL: REST de dcm4chee o HL7 ORM.
  - Identidad del paciente (PatientID y emisor) y qué hacer con un estudio que llega sin solicitud.
- **Datos sensibles:** los DICOM llevan datos de pacientes en los tags. Ningún dato real en logs,
  bitácoras, tests ni commits; los tests usan estudios sintéticos.
- **Visor:** OHIF o Cornerstone3D (MIT), no uno propio. Se incrusta con el token del usuario, sin
  credenciales de servicio en el navegador.
- **Licencias:** no enlaces librerías dcm4che (MPL/GPL/LGPL); consumir el arc por red es válido.
  Para parsear DICOM en .NET, fo-dicom (MS-PL) es candidata, sujeta al gate de licencias.

## Frontend

`InteractiveWebAssembly` global, **sin prerenderizado**: el host sirve el shell y los estáticos sin
autenticar y nunca prerenderiza datos de negocio. UI con **Fluent UI Blazor v5**
(`Microsoft.FluentUI.AspNetCore.Components` e `.Icons`, MIT, misma versión ambos) y componentes Razor
pequeños; sin Bootstrap ni MudBlazor. El layout es `FluentLayout` + `<FluentProviders />`; los estilos
propios van en `app.css` con prefijo `zr-` y usan los tokens de Fluent (`var(--color…)`, `var(--spacing…)`).
Los inputs de Fluent conservan estado interno: si revierte un cambio optimista, fuerza el re-render
(p. ej. `@key`, como en `TodoItemRow`). En bUnit se seleccionan los web components (`fluent-button`,
`fluent-checkbox`, `fluent-text-input`), no `button`/`input`, y el fixture registra `AddFluentUIComponents()`.

Los permisos llegan de Keycloak UMA a un estado en memoria (se descarta al cambiar la identidad y se
refresca periódicamente). Envuelve la UI protegida en `<AccessGuard Resource="..." Scope="...">` para
no instanciar componentes que cargan datos sin el permiso; la API sigue siendo la autoridad. Un token
de acceso vencido debe entrar al flujo de recuperación de sesión OIDC, no quedar cacheado como
identidad autenticada sin permisos.

Solo la configuración pública allowlisteada llega al WASM por `/client-settings`. Nunca serialices
configuración arbitraria ni secretos. `Api/Generated/` es generado: **nunca lo edites a mano**.
Mantén el parcial que bufferiza las respuestas de forma asíncrona antes de deserializar, porque los
streams del navegador no admiten lecturas síncronas.

## Comandos

> Desarrollo local: PostgreSQL y Keycloak son los del `docker-compose` del repo **LISApp.Project**
> (compartido; no hay compose propio). ZentriRad usa en ellos la BD `zentrirad` (rol `zentrirad`) y
> el realm `zentri-rad`; no toques la BD `lisapp` ni el realm `LISApp`. Ver `README.md`.

```powershell
dotnet restore
dotnet tool restore                    # dotnet-ef local, misma versión que EF Core
dotnet build zentri-rad.slnx
# (en el repo LISApp.Project) docker compose up -d
./scripts/Ensure-ZentriRadDatabase.ps1 -Apply            # BD y rol zentrirad; lee ZENTRIRAD_DB_PASSWORD
./src/Tools/Keycloak/Config-ZentriRad.ps1 -Apply         # realm, clientes y permisos; lee KEYCLOAK_ADMIN_PASSWORD
dotnet run --project zentri-rad.AppHost
```

Sin `-Apply` ambos scripts solo muestran el plan; `Config-ZentriRad.ps1 -Verify` sale con código 1 si hay
diferencias. La cadena `ConnectionStrings:ZentriRadDb` va en user secrets del Api y del AppHost
(`dotnet user-secrets set`, sin valores en archivos versionados). El AppHost registra los proyectos con
`AddDotnetProject` y pasa a Api/WebUI la configuración de Keycloak y CORS.

Cambio de contrato → compila la API en Debug (regenera `specification.json` y el cliente), revisa
ambos diffs y recompila el frontend. Los builds Release y `-p:SkipNSwag=True` no regeneran nada.
NSwag queda en la versión fijada; no la subas sin evaluar el cambio de contrato.

Migraciones:

```powershell
dotnet ef migrations add <Nombre> --project src/Backend/ZentriRad.Infrastructure --startup-project src/Backend/ZentriRad.Api --output-dir Data/Migrations
dotnet ef database update --project src/Backend/ZentriRad.Infrastructure --startup-project src/Backend/ZentriRad.Api
```

## Pruebas

- **Solo asserts nativos de NUnit. No agregues FluentAssertions**; el gate de licencias lo bloquea.
- Backend: pruebas funcionales con PostgreSQL en Testcontainers (requiere Docker). Heredan un
  fixture base que reinicia la BD por prueba y acceden a los servicios con helpers de scope. Nunca
  apuntes las pruebas a las bases de desarrollo.
- Frontend: bUnit con un fixture compartido (autenticación y transportes de API/UMA falsos).
- El test de contrato OpenAPI protege el baseline publicado (rutas, operationIds, esquemas, códigos).
  **Nunca actualices el baseline para esconder un cambio de contrato no aprobado.**
- Debes hacer `await` a `Assert.ThrowsAsync` y similares en pruebas `async Task`.
- Replica las carpetas de features, nombra las clases `<CasoDeUso>Tests`, usa métodos como
  `ShouldCreateStudyRequest` y cubre éxito y falla de validación.

## Bitácora — obligatoria

Al terminar cada tarea de implementación, agrega `docs/bitacora/AAAAMMDDHHMMSS_Titulo.md` con la
fecha local de America/Santiago. Registra objetivo, cambios, decisiones, comandos de validación con
sus resultados **reales**, pendientes y limitaciones. Distingue lo completado de lo pendiente. Sin
credenciales ni datos de pacientes. Si el nombre ya existe para otra tarea, elige otro título.

## Planes

Viven en `docs/planes/AAAAMMDDHHMMSS_Titulo.md` (título en PascalCase; marca de tiempo = creación del
archivo en America/Santiago). Los terminados pasan a `docs/planes/historico/`.

**Regla de alcance:** una planificación termina en la propuesta. Un "sí" del usuario no autoriza las
etapas siguientes; haz solo lo aprobado.

## Convenciones

Cuatro espacios, namespaces file-scoped, llaves en línea propia, nullable habilitado. PascalCase en
tipos y miembros, camelCase en locales y parámetros, `_camelCase` en campos privados. Sin
configuración global de formato: imita el archivo que editas.

Dependencias: solo licencias permisivas (MIT, Apache-2.0, BSD, MS-PL). Nada de pago, GPL/AGPL ni
licencias con tope de ingresos. El gate de CI marca paquetes nuevos y cambios de licencia.

Commits: asuntos cortos y descriptivos, en español o inglés, sin prefijos. PRs: describe cambios de
comportamiento, validación realizada, migraciones y configuración, y agrega capturas si hay UI.
