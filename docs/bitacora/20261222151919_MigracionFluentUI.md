# MigracionFluentUI: reemplazo de Bootstrap por Fluent UI Blazor

Fecha (America/Santiago): 2026-12-22.

## Objetivo
Reemplazar todo lo relacionado con Bootstrap (CSS, JS, clases utilitarias) en la WebUI por Fluent UI.

## Cambios
- `ZentriRad.WebUI.Client.csproj`: `Microsoft.FluentUI.AspNetCore.Components` 5.1.0 y
  `Microsoft.FluentUI.AspNetCore.Components.Icons` 5.1.0 (ambos MIT).
- `_Imports.razor` del Client: `@using Microsoft.FluentUI.AspNetCore.Components` y alias `Icons`.
- `Program.cs` del Client: `builder.Services.AddFluentUIComponents()`.
- Host `App.razor`: se quitan `bootstrap.min.css` y `bootstrap.bundle.min.js`; se agrega el bundle CSS de
  Fluent; `<body use-reboot>` activa el reboot de Fluent.
- Eliminado `ZentriRad.WebUI/wwwroot/lib/bootstrap` completo.
- `app.css`: sin overrides de Bootstrap (`form-floating`, `form-check-input`); clases propias `zr-*` sobre
  tokens de Fluent. `Error.razor` usa `zr-text-danger`.
- `MainLayout`: `FluentLayout` (Header + Content) y `<FluentProviders />`.
- `NavMenu`/`LoginDisplay`: barra con `FluentAnchorButton`/`FluentButton` e íconos Fluent.
- `AccessGuard`, `Routes`, `Index`, `Detail`: alertas → `FluentMessageBar` (con `role="alert"`), "Reintentar"
  en `ActionsTemplate`, cargas con `FluentSpinner`, contadores con `FluentBadge`, botones `FluentButton`.
- `TodoListForm`: `FluentTextInput` (`Immediate`) + `FluentButton` submit dentro del `<form>`.
- `TodoItemRow`: `FluentCheckbox`; se recrea con `@key` cuando el padre revierte el cambio optimista
  (el componente conserva su estado interno y quedaba marcado tras un fallo de la API).
- Pruebas bUnit: el fixture registra `AddFluentUIComponents()`; selectores pasan a `fluent-checkbox`,
  `fluent-text-input`, `fluent-button`, `fluent-badge`; tachado verificado con `zr-completed`.
- `CLAUDE.md`: sección Frontend actualizada (Fluent UI en vez de Bootstrap).

## Decisiones
- Fluent UI Blazor v5 (5.1.0, disponible en la caché local) en vez de v4.
- Se mantiene `<ul>/<li>` y `<label for>` nativos para la semántica de listas; estilos con tokens Fluent.
- El host no registra servicios Fluent: no renderiza componentes Fluent (solo el shell y `Error.razor`).

## Validación (resultados reales)
- `dotnet build zentri-rad.slnx`: compilación correcta (persisten avisos BL0012 de `StateHasChanged` en
  `Index`/`Detail`, en código no modificado).
- `dotnet test tests/Frontend/ZentriRad.WebUI.Tests`: 14/14 superadas. Antes del ajuste de `@key` fallaba
  `ShouldRevertAndShowErrorWhenApiFails` (checkbox seguía marcado tras el fallo).
- `dotnet run --project zentri-rad.AppHost` + captura con Playwright (Edge): la página de inicio carga con el
  estilo Fluent (barra de marca, íconos, botones, tipografía).

## Pendientes y limitaciones
- No se verificó visualmente `/todo-lists` autenticado: el realm `zentri-rad` responde 404 en el Keycloak
  compartido (falta `Config-ZentriRad.ps1 -Apply`), así que el login falla con error de CORS/red.
- No se corrió la suite de backend (sin cambios de backend).
- Envío del formulario con Enter dentro de `fluent-text-input` no verificado en navegador.
