---
name: actualizar-docs-api
description: Mantiene al día la documentación de la API de ZENTRI RAD (textos de Swagger/OpenAPI y docs/api). Úsala siempre que un cambio agregue, quite, renombre o modifique un endpoint de src/Backend/ZentriRad.Api/Endpoints, cambie su permiso o sus reglas (validaciones, idempotencia, errores, integración con dcm4chee), agregue un grupo de endpoints, o cambie qué componente del frontend llama a la API; también cuando pidan "actualizar la documentación de la API", "documentar este endpoint", "regenerar docs/api" o revisar si Swagger quedó desactualizado. Aplícala al terminar cualquier tarea de backend que toque el contrato, aunque nadie mencione la documentación.
---

# Actualizar la documentación de la API

> **Estado del repo:** existen `Endpoints/`, NSwag, `specification.json`, la prueba de contrato
> (`OpenApiContractTests`, baseline en `tests/Backend/ZentriRad.Application.FunctionalTests/Baselines/openapi-baseline.json`)
> y `docs/api/` con un documento por grupo escrito **a mano** (hoy `todo-lists.md`). **No existen**
> `ApiDocumentation.cs`, `docs/api/areas.json`, `scripts/Update-ApiDocs.cs` ni `Baselines/CHANGELOG.md`:
> no los crees por tu cuenta (propón montarlos como tarea aparte). Mientras tanto, los pasos 4 y 5 se
> hacen a mano: edita el documento del grupo en `docs/api/` (rutas, permisos, cuerpos, errores 400/404)
> a partir de `specification.json` y los comentarios XML, y omite los comandos del generador.

La documentación de la API vive en tres capas que se derivan una de otra:

1. **Comentarios XML sobre cada handler** de `src/Backend/ZentriRad.Api/Endpoints/*.cs`. Es lo
   único que se escribe a mano. `ApiDocumentation.cs` (en la API) tiene los textos generales y la
   descripción de cada grupo.
2. **Contrato generado.** Al compilar la API en Debug, NSwag copia esos textos a
   `wwwroot/api/specification.json` (lo que muestra Swagger) y al cliente del frontend
   (`ZentriRad.WebUI.Client/Api/Generated/`).
3. **`docs/api/`.** `scripts/Update-ApiDocs.cs` la genera desde el contrato, el permiso real de cada
   ruta y las llamadas del frontend.

Por eso el trabajo siempre va en ese orden: texto en el handler, compilar, línea base, generar.
Editar a mano `specification.json`, el cliente generado o los `.md` de área no sirve: la siguiente
generación lo pisa.

## 1. Ubica qué cambió

Mira el diff de `Endpoints/` y de los servicios que esos handlers llaman (`git diff`, o contra la
rama principal si el trabajo ya tiene commits). Interesan: operaciones nuevas, eliminadas o
renombradas, permisos distintos y cambios de comportamiento que la descripción ya no refleje (una
validación nueva, otra regla de idempotencia, otro código de error, otra respuesta ante una falla
de dcm4chee).

Si el cambio solo movió qué componente del frontend llama a una operación, salta al paso 4.

## 2. Escribe o corrige los comentarios XML

Lee el servicio que hay detrás del handler antes de escribir. El nombre del método no alcanza: lo
útil para quien integra son las reglas que no se ven en la firma.

```csharp
/// <summary>Crea una solicitud de estudio y la publica en la lista de trabajo.</summary>
/// <remarks>Requiere paciente y modalidad vigentes. Idempotente por el header `Idempotency-Key`: repetir la misma solicitud devuelve el id original y reutilizar la clave con otro cuerpo se rechaza con 400. Si el PACS rechaza la publicación de la MWL responde 409. Permiso requerido: `study-requests:write`.</remarks>
private static Task<Guid> CreateStudyRequestAsync(...)
```

- `<summary>`: una frase en español que diga qué hace, con punto final. Es el título en Swagger.
- `<remarks>`: en **una sola línea** (un salto de línea llega al contrato con la sangría del
  código). Cuenta lo que cambia la decisión de quien llama: qué devuelve, precondiciones,
  idempotencia, concurrencia, y los códigos de error que no son obvios (404, 409 por
  `IntegrationConflictException`, 403).
- Termina `<remarks>` con ``Permiso requerido: `recurso:scope`.`` usando el mismo par que
  `RequireProtectedResource`. Si la ruta solo usa `RequireAuthorization()`, termina con
  `Requiere una sesión autenticada, sin permiso específico.` El generador compara esta frase con el
  código y avisa si no coinciden.
- Usa comillas invertidas para nombres de campos y valores; Swagger las muestra como código. Evita
  `<`, `>` y `&`, que rompen el XML.
- Describe solo lo que verificaste en el código. Si una regla no está clara, léela en el servicio en
  vez de suponerla; una descripción equivocada es peor que una corta.
- **Sin datos de pacientes** en ejemplos ni descripciones (nombres, RUT, PatientID, UIDs reales).
  Usa valores sintéticos evidentes.
- No cambies rutas, nombres de clases de endpoints, nombres de handlers ni códigos de respuesta para
  "ordenar" la documentación: la ruta sale del nombre de la clase y el operationId del nombre del
  método, y ambos son contrato público.

Si agregaste un grupo (una clase nueva en `Endpoints/`), suma su descripción a la lista de grupos de
`ApiDocumentation.cs` y el grupo a un área en `docs/api/areas.json`.

## 3. Regenera el contrato y revisa la línea base

```powershell
dotnet build src/Backend/ZentriRad.Api
```

Debe ser Debug y sin `-p:SkipNSwag=True`; Release no regenera nada. Revisa los diffs de
`specification.json` y del cliente en `Api/Generated/`. Deben contener solo lo que esperabas.

La prueba de contrato OpenAPI compara cada ruta con la línea base aprobada (`Baselines/` en las
pruebas funcionales), textos incluidos, así que casi cualquier cambio de este flujo exige tocar la
línea base. Hay dos casos y conviene no mezclarlos:

- **Solo textos** (`summary`, `description`, `tags`, `info`): copia las rutas afectadas a la línea
  base y agrega una fila a `Baselines/CHANGELOG.md` que diga que es un cambio de textos.
- **Cambio de forma** (rutas, parámetros, esquemas, códigos de respuesta): la línea base solo se
  actualiza si el usuario pidió o aprobó ese cambio de contrato. Si aparece una diferencia de forma
  que nadie pidió, detente y muéstrasela; no la escondas actualizando la línea base. Una ruta
  retirada va además a la sección "Rutas retiradas" del CHANGELOG.

## 4. Regenera `docs/api`

```powershell
dotnet run --file scripts/Update-ApiDocs.cs
```

Reescribe los documentos por área y las tablas generadas del `README.md` (entre sus marcadores). El
resto del README es texto a mano: actualízalo si cambió una convención común (errores,
idempotencia, paginación).

El script termina con error y lista cada `PROBLEMA` cuando falta un `<summary>` o `<remarks>`, la
frase de permiso no coincide con el código, un grupo no tiene área o descripción, o sobra un
documento. Corrige la causa en su origen (paso 2 o `areas.json`) y vuelve a ejecutar los pasos 3 y 4.

Revisa el diff de `docs/api`: una operación que pasó a "no lo consume" o que perdió una página
suele indicar un componente renombrado o una llamada que el script no reconoce.

## 5. Comprueba y registra

```powershell
dotnet run --file scripts/Update-ApiDocs.cs -- --check
dotnet test tests/Backend/ZentriRad.Application.FunctionalTests --filter "FullyQualifiedName~OpenApiContractTests"
```

El primero debe decir que `docs/api` está al día; el segundo necesita Docker. Ajusta el nombre del
proyecto y de la prueba a los que existan. Si no puedes ejecutar algo, dilo en vez de darlo por
pasado.

Menciona en la bitácora de la tarea qué operaciones se documentaron o cambiaron y si se tocó la
línea base. Si la tarea fue solo de documentación, la bitácora sigue siendo obligatoria (ver
`CLAUDE.md`).
