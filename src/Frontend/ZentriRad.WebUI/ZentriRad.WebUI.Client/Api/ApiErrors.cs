using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace ZentriRad.WebUI.Client.Api;

/// <summary>Traduce errores de la API (ProblemDetails/ApiException) a mensajes en español.</summary>
public static class ApiErrors
{
    public static string Message(Exception exception)
    {
        if (exception is AccessTokenNotAvailableException)
        {
            return "La sesión no está disponible. Vuelve a iniciar sesión para continuar.";
        }

        if (exception is ZentriRadApiClientException api)
        {
            switch (api.StatusCode)
            {
                case 401:
                    return "La sesión expiró. Vuelve a iniciar sesión.";
                case 403:
                    return "No tienes permiso para esta operación.";
                case 404:
                    return "El registro no existe o ya no está disponible. Actualiza la consulta.";
                case 409:
                    return "Los datos cambiaron o la operación ya existe. Actualiza antes de continuar.";
                case 400:
                case 422:
                    return ValidationMessage(api.Response)
                        ?? "Revisa los datos ingresados antes de continuar.";
            }
        }

        return "No se pudo completar la solicitud. Comprueba la conexión y vuelve a intentarlo.";
    }

    // ProblemDetails de validación: { "errors": { "campo": ["mensaje"] } }.
    private static string? ValidationMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("errors", out var errors) &&
                errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .Where(error => error.Value.ValueKind == JsonValueKind.Array)
                    .SelectMany(error => error.Value.EnumerateArray())
                    .Select(value => value.GetString())
                    .Where(value => !string.IsNullOrWhiteSpace(value));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                {
                    return joined;
                }
            }

            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("detail", out var detail) &&
                detail.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(detail.GetString()))
            {
                return detail.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}
