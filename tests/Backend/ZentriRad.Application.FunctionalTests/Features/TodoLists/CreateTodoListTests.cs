using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Features.TodoLists.Dtos;
using ZentriRad.Domain.Entities;

using static ZentriRad.Application.FunctionalTests.Testing;

namespace ZentriRad.Application.FunctionalTests.Features.TodoLists;

public class CreateTodoListTests : BaseTestFixture
{
    [Test]
    public async Task ShouldCreateTodoList()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "  Compras  " }));

        var list = await AsUserAAsync(s => s.GetListAsync(id));
        Assert.That(list.Id, Is.EqualTo(id));
        Assert.That(list.Title, Is.EqualTo("Compras"));
        Assert.That(list.Items, Is.Empty);
    }

    [Test]
    public async Task ShouldRenameTodoList()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Viejo" }));

        await AsUserAAsync(s => s.RenameListAsync(id, new RenameTodoListRequest { Title = "Nuevo" }));

        Assert.That((await AsUserAAsync(s => s.GetListAsync(id))).Title, Is.EqualTo("Nuevo"));
    }

    [Test]
    public async Task ShouldRejectRenameWithEmptyTitle()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Viejo" }));

        await Assert.ThatAsync(
            () => AsUserAAsync(s => s.RenameListAsync(id, new RenameTodoListRequest { Title = "" })),
            Throws.TypeOf<ValidationException>());
    }

    [Test]
    public async Task ShouldRejectEmptyTitle()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "   " })));

        Assert.That(ex!.Errors, Is.Not.Empty);
        Assert.That(await CountAsync<TodoList>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldRejectTooLongTitle()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = new string('x', 201) })));

        Assert.That(await CountAsync<TodoList>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldAcceptTitleOfMaximumLength()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = new string('x', 200) }));

        Assert.That(id, Is.GreaterThan(0));
    }

    [Test]
    public async Task ShouldRejectUserWithoutId()
    {
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => AsUserAsync(null, s => s.CreateListAsync(new CreateTodoListRequest { Title = "X" })));
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => AsUserAsync("  ", s => s.GetListsAsync()));

        Assert.That(await CountAsync<TodoList>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldDeleteList()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Borrar" }));

        await AsUserAAsync(s => s.DeleteListAsync(id));

        await Assert.ThrowsAsync<NotFoundException>(() => AsUserAAsync(s => s.GetListAsync(id)));
    }

    [Test]
    public async Task ShouldDeleteListWithItems()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Con items" }));
        await AsUserAAsync(s => s.AddItemAsync(id, new AddTodoItemRequest { Title = "Uno" }));
        await AsUserAAsync(s => s.AddItemAsync(id, new AddTodoItemRequest { Title = "Dos" }));
        Assert.That(await CountAsync<TodoItem>(), Is.EqualTo(2));

        await AsUserAAsync(s => s.DeleteListAsync(id));

        Assert.That(await CountAsync<TodoList>(), Is.EqualTo(0));
        Assert.That(await CountAsync<TodoItem>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldReturnCountsInSummary()
    {
        var id = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "B lista" }));
        var empty = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "A vacía" }));
        var first = await AsUserAAsync(s => s.AddItemAsync(id, new AddTodoItemRequest { Title = "Uno" }));
        await AsUserAAsync(s => s.AddItemAsync(id, new AddTodoItemRequest { Title = "Dos" }));
        await AsUserAAsync(s => s.AddItemAsync(id, new AddTodoItemRequest { Title = "Tres" }));
        await AsUserAAsync(s => s.SetItemCompletedAsync(id, first, new SetTodoItemCompletedRequest { IsCompleted = true }));

        var summaries = await AsUserAAsync(s => s.GetListsAsync());

        Assert.That(summaries.Select(x => x.Title), Is.EqualTo(new[] { "A vacía", "B lista" }));
        Assert.That(summaries[0].Id, Is.EqualTo(empty));
        Assert.That(summaries[0].TotalItems, Is.EqualTo(0));
        Assert.That(summaries[0].CompletedItems, Is.EqualTo(0));
        Assert.That(summaries[1].TotalItems, Is.EqualTo(3));
        Assert.That(summaries[1].CompletedItems, Is.EqualTo(1));
    }
}
