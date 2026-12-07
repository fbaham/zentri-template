---
name: actualizar-permisos-keycloak
description: Mantiene alineados los permisos de Keycloak de ZENTRI RAD con el código. Úsala siempre que un cambio agregue, quite o cambie un `.RequireProtectedResource("recurso", "scope")` en src/Backend/ZentriRad.Api/Endpoints, agregue un grupo de endpoints protegido, cree o retire un perfil de usuario, cambie qué perfil puede hacer algo, o cuando falle el test de matriz de acceso; también cuando pidan "agregar un permiso", "dar acceso a un perfil", "nuevo rol", "sincronizar Keycloak", "actualizar la matriz" o revisar si los scripts de Keycloak quedaron al día. Aplícala al terminar cualquier tarea de backend que toque un permiso, aunque nadie mencione Keycloak.
---

# Actualizar los permisos de Keycloak

> **Estado del repo:** la matriz, el script y el test de matriz de acceso existen. Todavía hay un
> solo perfil (`zentrirad-user`) y un solo recurso (`todo-lists`); no existe un catálogo clínico.
> Comprueba que lo que uses siga existiendo y no inventes piezas que falten.

Los permisos de aplicación tienen **una sola fuente**: `src/Tools/Keycloak/ZentriRadProfiles.json` (la
matriz). El script `src/Tools/Keycloak/Config-ZentriRad.ps1` (con `KeycloakAdmin.psm1`) la lee y
deriva todo lo demás en el realm `zentri-rad`: roles de realm, recursos y scopes del cliente
`zentrirad-api`, una política de rol por perfil y un permiso por par `recurso:scope`. No hay
`Sync-Keycloak.ps1`: la sincronización va dentro de `Config-ZentriRad.ps1`.

Por eso, ante una ruta o un permiso nuevo, **lo que se edita es la matriz, no los scripts**. Nunca
cambies permisos en la consola de Keycloak ni en un realm exportado: `-Apply` deja el realm igual a la matriz.

## 1. Ubica qué pares cambiaron

Busca los pares del diff (`git diff`, o contra la rama principal si ya hay commits):

```powershell
git diff main -- src/Backend/ZentriRad.Api/Endpoints | Select-String 'RequireProtectedResource'
```

(Usa el nombre real de la rama principal.) Compáralos con la matriz. Interesan tres casos:

- **Par nuevo** que ningún rol tiene: hay que decidir quién lo recibe (paso 2).
- **Par que ya no usa ningún endpoint**: hay que quitarlo de todos los `grants` y de `unassigned`.
- **Endpoint que cambió de par**: es las dos cosas a la vez; revisa si los perfiles que tenían el
  par anterior deben recibir el nuevo.

El test de matriz de acceso (`AccessMatrixTests`) detecta los dos primeros casos. Úsalo como red, no
como único paso: no sabe quién debería tener el permiso.

## 2. Decide qué roles reciben cada par — pregunta

Asignar un permiso es una decisión de negocio y de seguridad clínica. **No la tomes solo.** Antes de
editar, muéstrale al usuario cada par nuevo con una propuesta y espera su respuesta. Para proponer,
mira quién ya tiene los otros scopes del mismo recurso y el flujo radiológico (solicitud → lista de
trabajo → adquisición en la modalidad → recepción y vínculo del estudio → informe → validación).

Los perfiles de ZENTRI RAD se leen de la matriz (hoy solo `zentrirad-user`). Si hacen falta
perfiles nuevos, pregunta al usuario cuáles quiere; no inventes un catálogo de roles. Convenciones:

- Nombres de rol con prefijo `zentrirad-` y en minúsculas con guiones.
- `kind` de rol: hoy solo `profile` (perfiles asignables). El usuario de desarrollo no es un rol
  aparte: se crea con `-DevelopmentUser`/`-DevelopmentPassword` y recibe `zentrirad-user`.

Reglas:

- Un `:read` suele acompañar a todos los perfiles que tienen la escritura del mismo recurso.
- Si el usuario no quiere que nadie lo tenga todavía (función oculta), el par va a `unassigned`
  (hoy vacío). Un par no puede estar a la vez en `unassigned` y en un rol.
- No agregues permisos "por si acaso" a perfiles existentes: cada par extra es acceso a datos
  clínicos e imágenes de pacientes.

## 3. Edita la matriz

Agrega el par a los `grants` de cada rol acordado, manteniendo el estilo del archivo (un rol por
bloque, `grants` en una línea, pares `recurso:scope` en minúsculas con guiones). Quita los pares
retirados de todos los lugares.

**Perfil nuevo** (`kind: profile`): además de la matriz, agrégalo a donde se documenten los perfiles
(si existe un catálogo de administración de usuarios en `ZentriRad.Application` o documentación en
`docs/`; hoy no existen).

Si el frontend debe mostrar u ocultar algo por el permiso nuevo, envuélvelo en
`<AccessGuard Resource="..." Scope="...">` con el mismo par.

## 4. ¿Hay que tocar los scripts? Casi nunca

`Config-ZentriRad.ps1` solo cambia si cambia **el modelo**, no los permisos. Detente y explícaselo al
usuario antes de editarlo si el cambio necesita:

- un `kind` de rol nuevo;
- otro cliente (por ejemplo, la cuenta de servicio hacia dcm4chee: su modelo de autenticación sigue
  **por definir** en `CLAUDE.md`, pregunta antes de decidir). El script crea hoy `zentrirad-webui`
  (público, PKCE) y `zentrirad-api`; los secretos van en user secrets o variables de entorno, nunca
  en archivos versionados.

Si el script cambia, actualiza también el test de matriz si aplica. No hay pruebas automáticas del
script (solo se valida con `-Verify` contra el Keycloak de desarrollo). Si el script debe correr en Windows PowerShell 5.1, guárdalo en UTF-8 con BOM, envía los cuerpos
JSON como bytes UTF-8 y serializa arreglos de un elemento con `ConvertTo-Json -InputObject`.

## 5. Comprueba

```powershell
dotnet test tests/Backend/ZentriRad.Application.FunctionalTests --filter "FullyQualifiedName~AccessMatrixTests"
```

Después, el plan contra el Keycloak de desarrollo (solo lectura; usa `-ServerUrl`/`-Realm` si
difieren de `http://localhost:8081`/`zentri-rad`). El script lee la contraseña administrativa de
`KEYCLOAK_ADMIN_PASSWORD` (o la pide sin eco): pídele al usuario que la defina en la sesión (nunca la
escribas en archivos ni en la conversación). Sin switches solo muestra el plan:

```powershell
./src/Tools/Keycloak/Config-ZentriRad.ps1
```

Muestra el plan al usuario. Debe contener solo lo esperado: el recurso o scope nuevo, los permisos
y las políticas de los roles tocados. Si propone quitar algo que nadie pidió, detente y averigua
por qué.

**`-Apply` cambia el Keycloak en uso**: ejecútalo solo si el usuario lo confirma. Para crear el
usuario de desarrollo añade `-DevelopmentUser <nombre> -DevelopmentPassword (Read-Host -AsSecureString)`
(solo con `-Apply`; la contraseña la escribe el usuario). Luego `./src/Tools/Keycloak/Config-ZentriRad.ps1 -Verify`
debe terminar con código 0, y las cuentas deben volver a iniciar sesión para refrescar sus permisos
UMA. Si no puedes ejecutar algo (sin Docker, sin Keycloak, script aún inexistente), dilo en vez de
darlo por hecho.

## 6. Documenta y registra

- Si cambió el permiso de un endpoint, aplica la skill `actualizar-docs-api`: la frase
  ``Permiso requerido: `recurso:scope`.`` de `<remarks>` debe coincidir con el código.
- Si cambió lo que puede hacer un perfil, actualiza su descripción en la documentación de
  administración de usuarios.
- En la bitácora de la tarea anota qué pares se agregaron o quitaron, a qué roles, quién lo decidió,
  el resultado real del test de matriz y del plan, y si se aplicó o quedó pendiente `-Apply`.
