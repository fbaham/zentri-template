---
name: planificar
description: Genera un plan de implementación por subtareas atómicas en docs/planes/ (convención del repo) optimizado para que lo ejecute un modelo más rápido.
disable-model-invocation: true
---

Actúa como arquitecto de software senior. Analiza la solicitud del usuario explorando solo los archivos estrictamente necesarios y genera un plan de ejecución en `docs/planes/AAAAMMDDHHMMSS_Titulo.md` (p. ej. `docs/planes/20261125193421_ExportarInformesCsv.md`). `Titulo` es corto en PascalCase. Si ese nombre ya existe, usa un título distinto en vez de sobrescribirlo.

Antes de escribir, anota la rama actual (`git branch --show-current`) y el commit base (`git log -1 --oneline`) y ponlos al inicio del plan.

**Nombre con la hora de creación:** escribe primero el plan como `docs/planes/_borrador_Titulo.md`. Luego lee su hora de creación desde la metadata del archivo con PowerShell: `(Get-Item docs/planes/_borrador_Titulo.md).CreationTime.ToString('yyyyMMddHHmmss')`. Renómbralo con `Move-Item` a `docs/planes/AAAAMMDDHHMMSS_Titulo.md` usando ese valor. Si la metadata no está disponible, usa la hora local actual de America/Santiago.

Reglas:

1. **No escribas implementación completa**, solo el plan técnico.
2. Divide el trabajo en **subtareas atómicas**. Cada una debe caber en una sesión corta: como máximo 3–5 archivos y una verificación. (No puedes medir tu porcentaje de contexto; usa estos límites.)
3. Para cada subtarea, incluye obligatoriamente:
   - **Título con casilla de avance:** `### - [ ] Subtarea N: <nombre>` (la skill `/ejecutar` la marca `- [x]` al terminar).
   - **Objetivo:** Qué logra esta subtarea.
   - **Archivos a crear/modificar:** Rutas exactas (según la estructura de `CLAUDE.md`) y qué cambiar en cada una (firmas de funciones, tipos, endpoints o componentes).
   - **Restricciones / Edge cases:** Qué evitar o validar.
   - **Verificación:** Comando o prueba exacta para confirmar que quedó bien antes de dar la subtarea por terminada.
4. Si la subtarea toca contrato de API, permisos o migraciones, indícalo y referencia las skills `actualizar-docs-api`, `actualizar-permisos-keycloak` o los pasos de migración de `CLAUDE.md`.
5. No hagas commit.

Al terminar, responde únicamente: "Plan generado en docs/planes/<archivo con AAAAMMDDHHMMSS>. Usa /ejecutar para correr las subtareas."
