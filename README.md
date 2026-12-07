# ZENTRI RAD

Sistema de información radiológica (RIS): solicitudes de estudio, lista de trabajo (MWL), recepción y
vínculo de estudios, informes, administración de usuarios y auditoría, integrado con el PACS
dcm4chee-arc-light. Hoy el repositorio contiene el esqueleto y un primer vertical de ejemplo (listados
de ToDo) de punta a punta. Detalle de convenciones en `CLAUDE.md` y `AGENTS.md`.

Stack: .NET 11, PostgreSQL 17.4 + EF Core 11, Keycloak (OIDC + UMA), Blazor WebAssembly y .NET Aspire.

## Requisitos

- .NET SDK 11 y `dotnet tool restore`.
- Docker, con el `docker-compose` del repo **LISApp.Project** (PostgreSQL y Keycloak compartidos; este repo
  no tiene compose propio). ZentriRad usa en ellos la BD `zentrirad` y el realm `zentri-rad`.
- PowerShell.

## Arranque en desarrollo

1. En el repo LISApp.Project: `docker compose up -d`.
2. Base de datos y rol (la contraseña viene de `ZENTRIRAD_DB_PASSWORD`; sin `-Apply` solo muestra el plan):

   ```powershell
   ./scripts/Ensure-ZentriRadDatabase.ps1 -Apply
   ```
3. Realm, clientes y permisos de Keycloak (contraseña administrativa en `KEYCLOAK_ADMIN_PASSWORD`; sin
   `-Apply` muestra el plan, `-Verify` comprueba). Para un usuario de desarrollo agrega `-DevelopmentUser` y
   `-DevelopmentPassword` (solo con `-Apply`):

   ```powershell
   ./src/Tools/Keycloak/Config-ZentriRad.ps1 -Apply
   ```
4. User secrets: define `ConnectionStrings:ZentriRadDb` en los de `src/Backend/ZentriRad.Api` y de
   `zentri-rad.AppHost` (`dotnet user-secrets set "ConnectionStrings:ZentriRadDb" "<cadena>"`). Nunca en
   archivos versionados.
5. Ejecutar:

   ```powershell
   dotnet run --project zentri-rad.AppHost
   ```

## Compilar y probar

```powershell
dotnet build zentri-rad.slnx          # Debug regenera specification.json y el cliente de la API
dotnet test tests/Backend/ZentriRad.Application.FunctionalTests   # requiere Docker (Testcontainers)
dotnet test tests/Frontend/ZentriRad.WebUI.Tests
```

La documentación de la API está en `docs/api`; bitácoras en `docs/bitacora`.
