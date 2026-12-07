# Migración de skills desde LISApp.Project

## Objetivo

Traer a ZENTRI RAD las skills de Claude Code de `LISApp.Project/.claude/skills` (solo las skills) y
adaptar a este proyecto las que eran específicas de LISApp.

## Cambios

Copiadas sin cambios a `.claude/skills/` (son genéricas de flujo de trabajo):

- `planificar`, `ejecutar`, `handoff`, `retomar`.

Adaptadas a ZENTRI RAD:

- `actualizar-docs-api`: rutas `ZentriRad.Api`, cliente generado del frontend, ejemplo de solicitud
  de estudio con `Idempotency-Key`, errores de integración con dcm4chee, regla de no usar datos de
  pacientes en la documentación y aviso de verificar qué piezas del flujo existen.
- `actualizar-permisos-keycloak`: se quitó la tabla de roles del laboratorio; los perfiles de
  ZENTRI RAD se leen de la matriz o se preguntan al usuario. Prefijo `zentri-rad-`, flujo radiológico
  y la autenticación hacia dcm4chee marcada como por definir.
- `probar-cambios` y `Invoke-PruebasPorCambio.ps1`: suites y rutas `ZentriRad.*`, sin tiempos ni
  fallas conocidas de LISApp, rama base `main` con respaldo a `master`, omite con aviso las suites
  que aún no existen y solo exige Docker si corre el backend.

## Decisiones

- No se crearon scripts, matriz, pruebas ni `docs/api`: las skills los nombran como diseño y piden
  verificar su existencia antes de usarlos.
- No se definió un catálogo de perfiles de usuario: es decisión de negocio pendiente.
- Nombre de la suite de frontend supuesto: `tests/Frontend/ZentriRad.WebUI.Tests` (siguiendo el
  proyecto `ZentriRad.WebUI` existente).

## Validación

- `diff -r` de la copia inicial contra el origen: idéntica.
- Parser de PowerShell sobre `Invoke-PruebasPorCambio.ps1`: 0 errores.
- Ejecución con `-SoloListar` en un repositorio git temporal con una carpeta de pruebas sintética:
  - cambio en `Features/StudyRequests` → nivel `cambio`, guardianes + `StudyRequests`;
  - cambio en `Infrastructure/Dcm4chee` → sube a `completo`;
  - sin cambios → guardianes; la suite de frontend inexistente se informa como omitida.
- Búsqueda de `lisapp`, `laboratorio` y `muestras` en `.claude/skills`: sin resultados.
- No se ejecutaron pruebas reales (no existen proyectos de pruebas).

## Pendientes y limitaciones

- zentri-rad aún no es un repositorio git: `planificar`, `ejecutar`, `handoff`, `retomar` y
  `probar-cambios` dependen de git.
- Definir perfiles de Keycloak, montar la matriz, el script de sincronización, la prueba de contrato
  OpenAPI y el generador de `docs/api`.
- Anotar en `probar-cambios` tiempos reales cuando existan las suites.
