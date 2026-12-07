---
name: retomar
description: Retoma el trabajo tras un /clear leyendo HANDOFF.md y el plan activo en docs/planes, verificando el estado con git antes de actuar.
---

Retoma el trabajo indicado en `HANDOFF.md` (raíz del proyecto). No modifiques código ni hagas commit al retomar.

1. **Lee `HANDOFF.md`.** Si no existe, dilo y detente.
2. **Verifica con git** y compara con lo que dice el handoff:
   - `git branch --show-current` debe coincidir con la rama indicada.
   - `git status --short` y `git log -1 --oneline` deben coincidir con los archivos y el commit descritos.
   - Si no coinciden, detente y explica la diferencia. No intentes corregirla.
3. **Ubica el plan activo.** Busca en `docs/planes/` el plan más reciente por nombre (`AAAAMMDDHHMMSS_Titulo.md`) que corresponda a la rama o a la subtarea del handoff. Lee solo la sección de la subtarea siguiente (la primera marcada `- [ ]` si el handoff no la nombra). Si el handoff no menciona un plan, dilo y pregunta cuál usar.
4. **Comprueba el punto de partida.** Ejecuta la verificación de la subtarea anterior tal como la describe el plan. Si falla, detente y muestra el resultado real.
5. **Resume en máximo 8 líneas:** rama, último commit, subtarea a ejecutar, archivos que vas a tocar y qué verificarás al final.
6. **Continúa sin preguntar** si todo coincidió (rama, commit, archivos y verificación previa): ejecuta la subtarea indicada en el handoff, con la misma mecánica de `/ejecutar` (subagente Sonnet, verificación, marcar `- [x]` en el plan). Si el usuario escribió `/retomar solo-leer` (o similar), termina en el resumen con "Listo para ejecutar la Subtarea N." sin ejecutarla.

Reglas: no borres `HANDOFF.md`, no hagas commit y no ejecutes subtareas que no sean la indicada. Ante cualquier diferencia o verificación fallida, detente (pasos 2 y 4), nunca continúes.