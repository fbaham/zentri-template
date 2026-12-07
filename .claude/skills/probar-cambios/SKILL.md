---
name: probar-cambios
description: Ejecuta las pruebas de ZENTRI RAD por niveles para no correr siempre la suite completa del backend (funcional, en serie contra PostgreSQL de Testcontainers). Úsala siempre que haya que verificar un cambio con pruebas, cuando pidan "correr las pruebas", "probar esto", "¿pasan los tests?", "pruebas rápidas", "solo las pruebas de X", o al terminar una tarea que tocó código; elige el nivel rápido, por cambio o completo según lo que cambió. No la uses para escribir pruebas nuevas ni para arreglar una prueba que falla.
---

# Probar cambios por niveles

> **Estado del repo:** ZENTRI RAD recién empieza y puede no tener todavía proyectos de pruebas. El
> script omite las suites que no existen y lo avisa; si no queda ninguna, termina con error. No
> digas que "pasan las pruebas" cuando no se ejecutó ninguna.

Suites previstas (rutas de `CLAUDE.md`; ajusta el script si cambian):

| Suite | Tipo |
|---|---|
| `tests/Frontend/ZentriRad.WebUI.Tests` | bUnit, rápida |
| `tests/Backend/ZentriRad.Application.FunctionalTests` | funcional con PostgreSQL en Testcontainers, lenta |

El backend es lo lento: corre en serie contra un único PostgreSQL y muchas pruebas arman el flujo
entero (solicitud → lista de trabajo → recepción del estudio → informe) antes de verificar algo. Por
eso el ahorro está en elegir qué carpetas `Features/<Area>` del backend correr. Cuando haya tiempos
reales medidos, anótalos aquí con la fecha y la máquina.

## El script

```powershell
./.claude/skills/probar-cambios/Invoke-PruebasPorCambio.ps1 -Nivel cambio -SoloListar   # qué correría y por qué
./.claude/skills/probar-cambios/Invoke-PruebasPorCambio.ps1 -Nivel cambio               # lo ejecuta
```

Requiere PowerShell 7 y un repositorio git.

| Nivel | Qué corre |
|---|---|
| `rapido` | Suites livianas (frontend) y guardianes del backend |
| `cambio` (por omisión) | Lo rápido + las áreas del backend afectadas por el diff contra la rama base |
| `completo` | Todas las suites enteras, igual que CI |

Opciones: `-Base <ref>` (por omisión `refs/heads/main`, o `refs/heads/master` si `main` no existe),
`-Areas StudyRequests,Reports` para agregar carpetas a mano, `-Archivos <rutas>` para ver qué
correría un cambio dado sin tocar el árbol, `-Configuracion Release`, `-SinCompilar` si ya
compilaste.

El script compila con `-p:SkipNSwag=True`: probar no regenera el contrato. Si cambiaste el contrato,
compila la API en Debug antes (ver `CLAUDE.md`). Sale con código 1 si algo falla y deja los TRX en una
carpeta temporal que indica al final.

## Qué pruebas importan y cuándo

Las pruebas protegen reglas clínicas y la integración con el PACS. Lo que cambia es *cuándo* hace
falta correrlas.

- **Guardianes (siempre):** carpetas `Contracts` (contrato OpenAPI, matriz de acceso Keycloak,
  autorización), `Infrastructure` (esquema, inicializador, sembrado) y `Common` de las pruebas de
  backend. Detectan cambios de contrato, de permisos o de esquema que afectan todo el sistema.
- **Áreas del backend (cuando se tocan):** cada carpeta `tests/.../Features/<Area>`. El script corre un
  área cuando alguno de sus archivos nombra `ZentriRad.Application.Features.<Feature>` de un archivo
  cambiado, o cuando cambia la propia carpeta de pruebas. Un endpoint de `Api/Endpoints` se resuelve
  por los namespaces de feature que usa.
- **Suben siempre a completo:** `Domain`, `Infrastructure` (migraciones, `DbContext` y la capa
  anticorrupción de dcm4chee), `Application/Common`, `DependencyInjection.cs`, todo `Api/` fuera de
  `Endpoints/`, la raíz de las pruebas de backend (`Testing*.cs`, fixture base, fábrica),
  `Security/`, `Baselines/`, `zentri-rad.ServiceDefaults` y `Directory.*.props`/`global.json`.
- **Feature base:** si una feature termina siendo la base de casi todas las pruebas (por ejemplo, un
  helper de `Testing` que crea solicitudes de estudio por una interfaz de `Common`), agrégala a la
  lista `$compartido` del script; si no, el nivel `cambio` no verá esa dependencia.
- **Excluidas:** las pruebas marcadas `[Explicit]` (rendimiento, circuitos contra Keycloak o un
  dcm4chee en contenedor). No las actives salvo que lo pidan. Ninguna prueba apunta al PACS real.

## Cómo elegir el nivel

1. **Mientras trabajas en algo:** `cambio`. Si solo tocaste frontend, queda en guardianes + frontend.
2. **Antes de commit o al cerrar una tarea:** `cambio`. Si el diff sube a `completo`, córrelo en segundo
   plano (`run_in_background`) y sigue con otra cosa mientras tanto.
3. **Antes de abrir o actualizar un PR, o si el usuario pide "todas":** `completo`. CI lo vuelve a correr
   igual, así que el nivel `cambio` nunca reemplaza la validación del PR.

En la bitácora y en el PR, escribe el nivel que corriste y el resultado real, por ejemplo "pruebas nivel
cambio (guardianes + StudyRequests): 48/48". Menciona las suites omitidas. No digas "pasan todas las
pruebas" si corriste un nivel parcial.

## Fallas

- Lee los nombres y mensajes que imprime el script. No modifiques una línea base (`Baselines/`, el
  conteo de la matriz de acceso) para que una prueba pase: eso es un cambio de contrato que decide el
  usuario.
- Si una prueba de frontend falla una vez y pasa al repetirla sola, avisa que es inestable en vez de
  ocultarlo.
- Una falla que ya estaba en la base no es tuya: compruébalo corriendo la misma prueba sobre la rama
  base en otro worktree (no uses `git stash`, que se comparte entre worktrees) y repórtala aparte.
  Si encuentras fallas conocidas en la base, anótalas aquí con la fecha.
- Sin Docker no corre el backend; el script lo avisa antes de empezar.

## Límites

La selección por área es una ayuda, no una garantía. Si un servicio de otra feature se usa a través de
una interfaz de `Common` o de un helper de `Testing`, el script no ve la dependencia. Cuando dudes, agrega
el área con `-Areas` o corre `completo`.
