using Bunit;
using TodoListsPage = ZentriRad.WebUI.Client.Features.TodoLists.Pages.Index;

namespace ZentriRad.WebUI.Tests;

public class TodoListsIndexTests
{
    [Test]
    public void ShouldListTodoListsWithProgress()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (1, "Pan", true), (2, "Leche", false), (3, "Té", true)));
        fixture.Api.Lists.Add(UiFixture.List(2, "Trabajo", (4, "Informe", false)));

        var view = fixture.Context.Render<TodoListsPage>();

        view.WaitForAssertion(() =>
        {
            var badges = view.FindAll("fluent-badge").Select(badge => badge.TextContent.Trim()).ToList();
            Assert.That(badges, Is.EqualTo(new[] { "2/3", "0/1" }));
            Assert.That(view.Markup, Does.Contain("Compras"));
            Assert.That(view.Markup, Does.Contain("Trabajo"));
        });
    }

    [Test]
    public void ShouldShowEmptyState()
    {
        using var fixture = new UiFixture("read,write");

        var view = fixture.Context.Render<TodoListsPage>();

        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("Aún no tienes listados.")));
    }

    [Test]
    public void ShouldCreateListAndRefresh()
    {
        using var fixture = new UiFixture("read,write");
        var view = fixture.Context.Render<TodoListsPage>();
        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("Aún no tienes listados.")));

        view.Find("fluent-text-input[placeholder='Título del nuevo listado']").Change("  Nuevo listado  ");
        view.Find("form").Submit();

        view.WaitForAssertion(() =>
        {
            Assert.That(fixture.Api.Lists.Single().Title, Is.EqualTo("Nuevo listado"));
            Assert.That(fixture.Api.Calls, Is.EqualTo(new[]
            {
                "GetTodoListsAsync", "CreateTodoListAsync", "GetTodoListsAsync"
            }));
            Assert.That(view.FindAll("li a").Select(link => link.TextContent.Trim()), Is.EqualTo(new[] { "Nuevo listado" }));
            Assert.That(view.Markup, Does.Not.Contain("Aún no tienes listados."));
        });
    }

    [Test]
    public void ShouldHideWriteButtonsWithoutWriteScope()
    {
        using var fixture = new UiFixture("read");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras", (1, "Pan", false)));

        var view = fixture.Context.Render<TodoListsPage>();

        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("Compras")));
        Assert.That(view.FindAll("fluent-button"), Is.Empty);
        Assert.That(view.FindAll("form"), Is.Empty);
    }

    [Test]
    public void ShouldShowWriteButtonsWithWriteScope()
    {
        using var fixture = new UiFixture("read,write");
        fixture.Api.Lists.Add(UiFixture.List(1, "Compras"));

        var view = fixture.Context.Render<TodoListsPage>();

        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("Compras")));
        var buttons = view.FindAll("fluent-button").Select(button => button.TextContent.Trim()).ToList();
        Assert.That(buttons, Does.Contain("Crear listado"));
        Assert.That(buttons, Does.Contain("Renombrar"));
        Assert.That(buttons, Does.Contain("Eliminar"));
    }

    [Test]
    public void ShouldDenyAccessAndNotCallApiWithoutReadScope()
    {
        using var fixture = new UiFixture("");
        fixture.Api.Lists.Add(UiFixture.List(1, "Secreto"));

        var view = fixture.Context.Render<TodoListsPage>();

        view.WaitForAssertion(() => Assert.That(view.Markup, Does.Contain("No tienes permiso")));
        Assert.That(view.Markup, Does.Not.Contain("Secreto"));
        Assert.That(fixture.Api.Calls, Is.Empty);
    }
}
