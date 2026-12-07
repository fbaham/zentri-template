---
name: ejecutar
description: Ejecuta las subtareas de un plan de docs/planes una por una, cada una en un subagente Sonnet, verificando y marcando el avance en el plan. Úsala después de /planificar. Acepta un número de subtarea o una ruta de plan.
disable-model-invocation: true
---

Ejecuta el plan activo sin que el usuario deba cambiar de modelo ni limpiar el contexto entre subtareas.

Argumentos (opcionales): un número de subtarea (`3`) y/o la ruta de un plan. Sin argumentos, ejecuta todas las subtareas pendientes en orden.

## Pasos

1. **Ubica el plan.** Si no se indicó ruta, toma el más reciente en `docs/planes/` (por nombre `AAAAMMDDHHMMSS_Titulo.md`, sin `historico/`) cuya rama base coincida con `git branch --show-current`. Si hay duda, pregunta cuál usar.
2. **Verifica el punto de partida.** `git branch --show-current` y `git status --short`. Si la rama no coincide con la del plan o hay cambios ajenos a la subtarea anterior, detente y explica.
3. **Elige las subtareas pendientes:** las marcadas `- [ ]` (o la indicada por número). Respeta el orden del plan.
4. **Por cada subtarea**, lanza un subagente con la herramienta Agent:
   - `model: "sonnet"`, `subagent_type: "general-purpose"`.
   - El prompt incluye: el texto completo de esa subtarea, la ruta del plan, la instrucción de leer `CLAUDE.md`/`AGENTS.md` si necesita convenciones, y la regla de tocar solo los archivos de la subtarea.
   - Pídele que ejecute la **Verificación** del plan y devuelva el resultado real (comando y salida resumida), la lista de archivos tocados y cualquier desvío.
   - Las subtareas se ejecutan en secuencia, nunca en paralelo.
5. **Valida tú el resultado** (no confíes solo en el informe): `git status --short` y, si es barato, repite la verificación.
   - Si pasó: marca la subtarea como `- [x]` en el plan y continúa con la siguiente.
   - Si falló o hubo un desvío: detente, muestra el resultado real y pregunta cómo seguir.
6. **Paradas obligatorias.** Detente y pregunta antes de ejecutar una subtarea que:
   - cambie contrato de API, permisos de Keycloak o migraciones (indica qué skill aplica: `actualizar-docs-api`, `actualizar-permisos-keycloak`);
   - requiera una decisión no resuelta en el plan.
   Si el usuario ya aprobó ese tipo de cambio en su mensaje, procede.
7. **Al terminar todas las pendientes:** resume en máximo 8 líneas qué se hizo, qué verificaciones pasaron y qué queda. Recuerda que falta la bitácora (`docs/bitacora/`) y no la escribas salvo que el plan lo incluya como subtarea.

## Reglas

- No hagas commit. No ejecutes subtareas no pedidas ni fuera del plan.
- Un "sí" a ejecutar una subtarea no autoriza modificar el plan ni agregar etapas nuevas.
- Si el contexto de esta sesión se llena o se corta, usa `/handoff` y luego `/retomar`; el plan ya conserva las subtareas hechas.
