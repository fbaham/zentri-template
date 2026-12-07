using Bunit;
using ZentriRad.WebUI.Client;
using ZentriRad.WebUI.Client.Features.TodoLists.Pages;

namespace ZentriRad.WebUI.Tests;

public class TodoDetailCheckboxTests
{
    private static IRenderedComponent<Detail> RenderDetail(UiFixture fixture, int id = 1)
        => fixture.Context.Render<Detail>(parameters => parameters.Add(p => p.Id, id));

    [Test]
    public void ShouldCheckItemCallApiAndStrikeThroughText()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (7, "Pan", false)));
        var view = RenderDetail(fixture);
        view.WaitForElement("input[type=checkbox]");

        view.Find("input[type=checkbox]").Change(true);

        view.WaitForAssertion(() =>
        {
            Assert.That(fixture.Api.CompletedCalls, Is.EqualTo(new[] { (1, 7, true) }));
            Assert.That(view.Find("li label").ClassList, Does.Contain("text-decoration-line-through"));
            Assert.That(view.Find("input[type=checkbox]").HasAttribute("disabled"), Is.False);
        });
    }

    [Test]
    public void ShouldDisableCheckboxWhileCallIsInFlightAndNotDuplicateCall()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (7, "Pan", false)));
        var pending = new TaskCompletionSource();
        fixture.Api.OnSetCompleted = () => pending.Task;
        var view = RenderDetail(fixture);
        view.WaitForElement("input[type=checkbox]");

        view.Find("input[type=checkbox]").Change(true);
        view.WaitForAssertion(() => Assert.That(view.Find("input[type=checkbox]").HasAttribute("disabled"), Is.True));
        // Segundo clic con la llamada en curso: no debe generar otra solicitud.
        view.Find("input[type=checkbox]").Change(false);

        Assert.That(fixture.Api.CompletedCalls, Has.Count.EqualTo(1));

        pending.SetResult();
        view.WaitForAssertion(() =>
        {
            Assert.That(view.Find("input[type=checkbox]").HasAttribute("disabled"), Is.False);
            Assert.That(fixture.Api.CompletedCalls, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void ShouldRevertAndShowErrorWhenApiFails()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (7, "Pan", false)));
        fixture.Api.OnSetCompleted = () => throw new ZentriRadApiClientException("fallo", 500, "", new Dictionary<string, IEnumerable<string>>(), null!);
        var view = RenderDetail(fixture);
        view.WaitForElement("input[type=checkbox]");

        view.Find("input[type=checkbox]").Change(true);

        view.WaitForAssertion(() =>
        {
            Assert.That(view.Find("[role=alert]").TextContent, Does.Contain("No se pudo completar la solicitud"));
            Assert.That(view.Find("li label").ClassList, Does.Not.Contain("text-decoration-line-through"));
            Assert.That(view.Find("input[type=checkbox]").HasAttribute("checked"), Is.False);
            Assert.That(view.Find("input[type=checkbox]").HasAttribute("disabled"), Is.False);
        });
    }

    [Test]
    public void ShouldShowListNotFoundOn404()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.OnGetList = _ => throw new ZentriRadApiClientException("no existe", 404, "", new Dictionary<string, IEnumerable<string>>(), null!);

        var view = RenderDetail(fixture, 99999);

        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("Listado no encontrado")));
        Assert.That(view.FindAll("input[type=checkbox]"), Is.Empty);
    }

    [Test]
    public void ShouldDisableCheckboxWithoutWriteScope()
    {
        using var fixture = new UiFixture("read");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (7, "Pan", false)));
        var view = RenderDetail(fixture);

        view.WaitForElement("input[type=checkbox]");

        Assert.That(view.Find("input[type=checkbox]").HasAttribute("disabled"), Is.True);
        Assert.That(view.FindAll("button"), Is.Empty);
    }
}
