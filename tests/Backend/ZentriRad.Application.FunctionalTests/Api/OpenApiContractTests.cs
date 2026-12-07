using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZentriRad.Application.FunctionalTests.Api;

// Protege el contrato público: compara el specification.json generado por NSwag con el baseline
// aprobado (Baselines/openapi-baseline.json). Revisa rutas, métodos, operationIds, parámetros, cuerpos,
// códigos de respuesta y esquemas (propiedades, tipos, requeridos y enumeraciones). Los textos
// descriptivos (summary/description) no forman parte de la comparación.
//
// Cómo actualizar el baseline CONSCIENTEMENTE: solo cuando el cambio de contrato esté aprobado.
//   1. Compila la API en Debug (regenera wwwroot/api/specification.json y el cliente) y revisa ambos diffs.
//   2. Copia el spec sobre Baselines/openapi-baseline.json en el mismo commit que el cambio de contrato.
//   3. Describe el cambio en el PR. NUNCA actualices el baseline para esconder un cambio no aprobado.
public class OpenApiContractTests
{
    private const string BaselineFile = "Baselines/openapi-baseline.json";
    private const string GeneratedFile = "Contract/specification.json";

    private static readonly string[] HttpMethods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    private static JsonNode Load(string relativePath) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, relativePath)))!;

    [Test]
    public void ShouldMatchPublishedBaseline()
    {
        var baseline = Describe(Load(BaselineFile));
        var current = Describe(Load(GeneratedFile));

        var removed = baseline.Except(current).Order().ToList();
        var added = current.Except(baseline).Order().ToList();

        Assert.That(removed.Count + added.Count, Is.Zero,
            "El contrato OpenAPI generado difiere del baseline publicado." + Environment.NewLine
            + "Quitado o modificado respecto del baseline (" + removed.Count + "):" + Environment.NewLine + string.Join(Environment.NewLine, removed.Select(x => "  - " + x)) + Environment.NewLine
            + "Agregado o modificado en el contrato actual (" + added.Count + "):" + Environment.NewLine + string.Join(Environment.NewLine, added.Select(x => "  + " + x)) + Environment.NewLine
            + "Si el cambio está aprobado, actualiza el baseline como indica el comentario de esta clase.");
    }

    [Test]
    public void ShouldDescribeTheExpectedOperations()
    {
        // Guarda contra un baseline vacío o truncado que haría pasar la comparación sin proteger nada.
        var facts = Describe(Load(BaselineFile));

        Assert.Multiple(() =>
        {
            Assert.That(facts.Count(x => x.Contains(" operationId=")), Is.GreaterThan(0));
            Assert.That(facts.Count(x => x.StartsWith("schema ")), Is.GreaterThan(0));
            Assert.That(facts.Any(x => x.Contains(" response ")), Is.True);
        });
    }

    // Aplana el documento en hechos "clave valor" comparables como conjuntos, de modo que el mensaje
    // diga exactamente qué cambió.
    private static HashSet<string> Describe(JsonNode document)
    {
        var facts = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (path, pathItem) in document["paths"]?.AsObject() ?? [])
        {
            foreach (var method in HttpMethods)
            {
                if (pathItem?[method] is not JsonObject operation)
                {
                    continue;
                }

                var key = method.ToUpperInvariant() + " " + path;
                facts.Add($"{key} operationId={operation["operationId"]}");

                foreach (var parameter in operation["parameters"]?.AsArray() ?? [])
                {
                    facts.Add($"{key} parameter {parameter!["name"]} in={parameter["in"]} required={parameter["required"]?.ToString() ?? "false"} schema={Shape(parameter["schema"])}");
                }

                if (operation["requestBody"] is JsonObject body)
                {
                    facts.Add($"{key} requestBody required={body["required"]?.ToString() ?? "false"} {Content(body["content"])}");
                }

                foreach (var (code, response) in operation["responses"]?.AsObject() ?? [])
                {
                    facts.Add($"{key} response {code} {Content(response?["content"])}".TrimEnd());
                }
            }
        }

        foreach (var (name, schema) in document["components"]?["schemas"]?.AsObject() ?? [])
        {
            facts.Add($"schema {name} type={schema?["type"]} nullable={schema?["nullable"]?.ToString() ?? "false"}");

            var required = (schema?["required"]?.AsArray() ?? []).Select(x => x!.ToString()).ToHashSet();
            foreach (var requiredName in required)
            {
                facts.Add($"schema {name} required {requiredName}");
            }

            foreach (var (property, definition) in schema?["properties"]?.AsObject() ?? [])
            {
                facts.Add($"schema {name}.{property} {Shape(definition)}");
            }

            if (schema?["enum"] is JsonArray values)
            {
                facts.Add($"schema {name} enum=[{string.Join(",", values.Select(x => x!.ToJsonString()))}]");
            }
        }

        return facts;
    }

    private static string Content(JsonNode? content) =>
        content is JsonObject media
            ? string.Join(";", media.Select(x => $"{x.Key}={Shape(x.Value?["schema"])}").Order())
            : "no-content";

    // Representación canónica y compacta de un esquema: tipo, formato, nulabilidad, enum y referencias.
    private static string Shape(JsonNode? schema)
    {
        if (schema is not JsonObject node)
        {
            return "none";
        }

        if (node["$ref"] is { } reference)
        {
            return "ref:" + reference.ToString().Split('/').Last();
        }

        var parts = new List<string> { "type=" + node["type"] };
        if (node["format"] is { } format) parts.Add("format=" + format);
        if (node["nullable"] is { } nullable) parts.Add("nullable=" + nullable);
        if (node["enum"] is JsonArray values) parts.Add("enum=[" + string.Join(",", values.Select(x => x!.ToJsonString())) + "]");
        if (node["items"] is { } items) parts.Add("items=" + Shape(items));
        if (node["additionalProperties"] is JsonObject additional) parts.Add("additionalProperties=" + Shape(additional));
        if (node["oneOf"] is JsonArray oneOf) parts.Add("oneOf=[" + string.Join(",", oneOf.Select(Shape)) + "]");
        if (node["allOf"] is JsonArray allOf) parts.Add("allOf=[" + string.Join(",", allOf.Select(Shape)) + "]");
        return string.Join(" ", parts);
    }
}
