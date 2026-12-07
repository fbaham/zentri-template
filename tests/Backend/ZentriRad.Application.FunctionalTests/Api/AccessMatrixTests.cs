using System.Text.Json;
using Keycloak.AuthServices.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ZentriRad.Application.FunctionalTests.Api;

// La matriz src/Tools/Keycloak/ZentriRadProfiles.json es la única fuente de permisos de aplicación.
// Estas pruebas inspeccionan los endpoints reales de la API (sin base de datos ni Keycloak: el host
// arranca en modo de diseño, NSwag:GenerateDocument=true) y evitan que API y matriz se desalineen.
// Si falla porque un endpoint es nuevo, usa la skill actualizar-permisos-keycloak.
public class AccessMatrixTests
{
    private sealed record MatrixRole(string Name, string Kind, IReadOnlyList<string> Grants);

    private sealed record Matrix(IReadOnlyList<MatrixRole> Roles, IReadOnlyList<string> Unassigned)
    {
        public IEnumerable<string> ExplicitGrants => Roles.SelectMany(x => x.Grants).Where(x => x != "*");
    }

    private sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    // Modo diseño: no se aplica la migración ni se contacta la base de datos.
                    ["NSwag:GenerateDocument"] = "true",
                    ["ConnectionStrings:zentrirad"] = "Host=localhost;Database=never-used;Username=never;Password=never"
                }));
        }
    }

    private static Matrix ReadMatrix(string? file = null)
    {
        var path = file ?? Path.Combine(AppContext.BaseDirectory, "Keycloak", "ZentriRadProfiles.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var roles = document.RootElement.GetProperty("roles").EnumerateObject()
            .Select(x => new MatrixRole(
                x.Name,
                x.Value.GetProperty("kind").GetString()!,
                x.Value.GetProperty("grants").EnumerateArray().Select(grant => grant.GetString()!).ToList()))
            .ToList();
        var unassigned = document.RootElement.GetProperty("unassigned").EnumerateArray().Select(x => x.GetString()!).ToList();
        return new Matrix(roles, unassigned);
    }

    private sealed record EndpointInfo(string Name, IReadOnlyList<string> Pairs);

    private static List<EndpointInfo> ReadEndpoints()
    {
        using var factory = new ApiFactory();
        var source = factory.Services.GetRequiredService<EndpointDataSource>();
        return source.Endpoints
            .OfType<RouteEndpoint>()
            .Where(x => x.Metadata.GetMetadata<IEndpointNameMetadata>() is not null)
            .Select(x => new EndpointInfo(
                $"{string.Join("/", x.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])} /{x.RoutePattern.RawText?.TrimStart('/')} ({x.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName})",
                x.Metadata.GetOrderedMetadata<IProtectedResourceData>()
                    .Select(data => data.Resource + ":" + data.GetScopesExpression())
                    .ToList()))
            .ToList();
    }

    [Test]
    public void ShouldProtectEveryApplicationEndpoint()
    {
        var endpoints = ReadEndpoints();

        var unprotected = endpoints.Where(x => x.Pairs.Count == 0).Select(x => x.Name).Order().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(endpoints, Is.Not.Empty, "No se encontró ningún endpoint de la API.");
            Assert.That(unprotected, Is.Empty,
                "Estos endpoints no declaran .RequireProtectedResource(recurso, scope): " + string.Join("; ", unprotected));
        });
    }

    [Test]
    public void ShouldGrantEveryProtectedPairToSomeRoleOrDeclareItUnassigned()
    {
        var matrix = ReadMatrix();
        var declared = matrix.ExplicitGrants.Concat(matrix.Unassigned).ToHashSet();

        var missing = ReadEndpoints().SelectMany(x => x.Pairs).Distinct().Where(x => !declared.Contains(x)).Order().ToList();

        Assert.That(missing, Is.Empty,
            "La API exige pares que la matriz ZentriRadProfiles.json no declara: " + string.Join(", ", missing)
            + ". Asigna cada par a un rol o decláralo en unassigned (skill actualizar-permisos-keycloak).");
    }

    [Test]
    public void ShouldNotDeclarePairsThatNoEndpointRequires()
    {
        var matrix = ReadMatrix();
        var required = ReadEndpoints().SelectMany(x => x.Pairs).ToHashSet();

        var orphans = matrix.ExplicitGrants.Concat(matrix.Unassigned).Distinct().Where(x => !required.Contains(x)).Order().ToList();

        Assert.That(orphans, Is.Empty,
            "La matriz declara pares que ningún endpoint exige: " + string.Join(", ", orphans) + ".");
    }

    [Test]
    public void ShouldDeclareWellFormedRoles()
    {
        var matrix = ReadMatrix();
        var granted = matrix.ExplicitGrants.ToHashSet();
        string[] knownKinds = ["profile", "bootstrap", "service", "development"];

        Assert.Multiple(() =>
        {
            Assert.That(matrix.Roles, Is.Not.Empty);
            foreach (var role in matrix.Roles)
            {
                Assert.That(role.Name, Does.StartWith("zentrirad-"), role.Name);
                Assert.That(knownKinds, Does.Contain(role.Kind), role.Name);
                Assert.That(role.Grants, Is.Not.Empty, role.Name);
                Assert.That(role.Grants, Is.Unique, role.Name);
                Assert.That(role.Grants.Contains("*"), Is.EqualTo(role.Kind == "development"), role.Name);
                Assert.That(role.Grants.Where(x => x != "*"), Has.All.Match("^[a-z]+(-[a-z]+)*:[a-z]+(-[a-z]+)*$"), role.Name);
            }

            Assert.That(matrix.Unassigned, Is.Unique);
            Assert.That(matrix.Unassigned.Where(granted.Contains), Is.Empty, "Un par asignado a un rol no puede figurar en unassigned.");
        });
    }
}
