# TodoLists

Listados de tareas (ToDo) y sus ítems. Cada listado pertenece al usuario que lo crea; un listado ajeno responde
404 igual que uno inexistente. Base: `/api/TodoLists`. Permisos Keycloak UMA: recurso `todo-lists`, scopes `read` y `write`.

Consumido por el frontend en `ZentriRad.WebUI.Client/Features/TodoLists` (páginas `Index` y `Detail`) mediante el
cliente generado `ZentriRadApiClient`.

| Operación | Método y ruta | Permiso | Cuerpo | Respuesta | Errores |
|-----------|---------------|---------|--------|-----------|---------|
| `GetTodoListsAsync` | `GET /api/TodoLists` | `todo-lists:read` | - | `TodoListSummaryDto[]` | - |
| `GetTodoListAsync` | `GET /api/TodoLists/{id}` | `todo-lists:read` | - | `TodoListDto` | 404 |
| `CreateTodoListAsync` | `POST /api/TodoLists` | `todo-lists:write` | `CreateTodoListRequest` | id (`int`) | 400 |
| `RenameTodoListAsync` | `PUT /api/TodoLists/{id}` | `todo-lists:write` | `RenameTodoListRequest` | vacía | 400, 404 |
| `DeleteTodoListAsync` | `DELETE /api/TodoLists/{id}` | `todo-lists:write` | - | vacía | 404 |
| `AddTodoItemAsync` | `POST /api/TodoLists/{id}/items` | `todo-lists:write` | `AddTodoItemRequest` | id (`int`) | 400, 404 |
| `SetTodoItemCompletedAsync` | `PUT /api/TodoLists/{id}/items/{itemId}/completed` | `todo-lists:write` | `SetTodoItemCompletedRequest` | vacía | 404 |
| `DeleteTodoItemAsync` | `DELETE /api/TodoLists/{id}/items/{itemId}` | `todo-lists:write` | - | vacía | 404 |

## Reglas

- Listar devuelve solo los listados del usuario actual, con total de ítems y completados.
- `title` es obligatorio; máximo 200 caracteres en el listado y 300 en el ítem. Si no se cumple: 400.
- Eliminar un listado elimina sus ítems.
- Un ítem nuevo queda pendiente. `isCompleted: true` registra `completedAt`; `false` lo limpia.
- `id` e `itemId` son enteros.

## Cuerpos

| Esquema | Campos |
|---------|--------|
| `CreateTodoListRequest` | `title` (string) |
| `RenameTodoListRequest` | `title` (string) |
| `AddTodoItemRequest` | `title` (string) |
| `SetTodoItemCompletedRequest` | `isCompleted` (bool) |
| `TodoListSummaryDto` | `id`, `title`, `totalItems`, `completedItems` |
| `TodoListDto` | `id`, `title`, `items` (`TodoItemDto[]`) |
| `TodoItemDto` | `id`, `title`, `isCompleted`, `completedAt` (fecha-hora, nulo si pendiente) |
