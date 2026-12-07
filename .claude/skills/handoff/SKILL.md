---
name: handoff
description: Guarda un resumen compacto del avance actual en HANDOFF.md para reiniciar el contexto en una nueva sesión.
---

Actualiza (o crea) `HANDOFF.md` en la raíz del proyecto con máximo 30 líneas y exactamente estas cuatro secciones.

Antes de escribir, verifica los hechos con git en vez de confiar solo en la memoria de la sesión:
- `git branch --show-current`
- `git log -1 --oneline`
- `git status --short`
- `git diff --stat`

## Estado actual
- Rama y último commit.
- Subtarea completada y qué funciona.
- Validaciones ejecutadas, con comando y resultado real (pasó o falló). Si alguna no se ejecutó, escribe "no verificado".

## Archivos modificados
- Rutas tomadas de `git status` y `git diff --stat`, con el cambio clave en cada una.

## Decisiones / Restricciones
- Reglas técnicas acordadas que no se deben romper.

## Siguiente subtarea inmediata
- El próximo paso concreto para ejecutar al abrir la nueva sesión.

Uso: es el respaldo para cortar a mitad de un plan; el avance por subtarea ya queda marcado `- [x]` en el plan por `/ejecutar`. En "Siguiente subtarea inmediata" indica el plan y la subtarea (o la parte pendiente de una a medias).

Reglas de esta skill: no modifiques código, no hagas commit y no añadas `HANDOFF.md` a git.

Al terminar:
- Si el usuario escribió `/handoff clear`, ese argumento es la petición expresa de limpiar: llama a `mcp__ccd_session_mgmt__clear_session` con `session_id: "self"` (cárgala con ToolSearch si está diferida) y di solo "Handoff guardado. Sesión limpiada; usa /retomar."
- Si no, dime "Listo para /clear" y no agregues explicaciones extra.
