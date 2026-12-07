# API de ZENTRI RAD

Documentación por grupo de endpoints. Fuente del contrato: `src/Backend/ZentriRad.Api/wwwroot/api/specification.json`
(generado por NSwag al compilar la API en Debug) y comentarios XML de `src/Backend/ZentriRad.Api/Endpoints`.

> **Estado:** estos documentos se escriben a mano a partir del contrato. Todavía no existe el generador
> (`scripts/Update-ApiDocs.cs`), ni `ApiDocumentation.cs`, ni `areas.json`. Al cambiar un endpoint, actualiza el
> comentario XML, compila en Debug y corrige el documento del grupo.

| Grupo | Documento |
|-------|-----------|
| `TodoLists` | [todo-lists.md](todo-lists.md) |

## Convenciones comunes

- Rutas bajo `/api/<Grupo>`; el nombre del grupo sale del nombre de la clase del endpoint y el `operationId` del
  nombre del método (ambos son contrato público).
- Todas las rutas exigen un token de acceso Keycloak (realm `zentri-rad`) y un permiso UMA `recurso:scope`.
- Errores en ProblemDetails: 400 por validación, 404 si el recurso no existe (o no pertenece al usuario), 401/403 por
  autenticación o permiso. El contrato declara solo 200 por operación; los demás códigos se documentan en `<remarks>`.
- Idempotencia con `Idempotency-Key`: pendiente, aún no implementada.
