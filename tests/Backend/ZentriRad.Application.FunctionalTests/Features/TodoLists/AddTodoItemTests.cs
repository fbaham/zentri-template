using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Features.TodoLists.Dtos;
using ZentriRad.Domain.Entities;

using static ZentriRad.Application.FunctionalTests.Testing;

namespace ZentriRad.Application.FunctionalTests.Features.TodoLists;

public class AddTodoItemTests : BaseTestFixture
{
    [Test]
    public async Task ShouldAddItemToList()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));

        var itemId = await AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "  Leche  " }));

        var list = await AsUserAAsync(s => s.GetListAsync(listId));
        Assert.That(list.Items, Has.Count.EqualTo(1));
        Assert.That(list.Items[0].Id, Is.EqualTo(itemId));
        Assert.That(list.Items[0].Title, Is.EqualTo("Leche"));
        Assert.That(list.Items[0].IsCompleted, Is.False);
        Assert.That(list.Items[0].CompletedAt, Is.Null);
    }

    [Test]
    public async Task ShouldRejectEmptyItemTitle()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));

        await Assert.ThrowsAsync<ValidationException>(
            () => AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "" })));

        Assert.That(await CountAsync<TodoItem>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldRejectTooLongItemTitle()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));

        await Assert.ThrowsAsync<ValidationException>(
            () => AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = new string('x', 501) })));

        Assert.That(await CountAsync<TodoItem>(), Is.EqualTo(0));
    }

    [Test]
    public async Task ShouldRejectItemInMissingList()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserAAsync(s => s.AddItemAsync(99999, new AddTodoItemRequest { Title = "X" })));
    }

    [Test]
    public async Task ShouldDeleteItem()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));
        var itemId = await AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "Uno" }));

        await AsUserAAsync(s => s.DeleteItemAsync(listId, itemId));

        Assert.That((await AsUserAAsync(s => s.GetListAsync(listId))).Items, Is.Empty);
        await Assert.ThrowsAsync<NotFoundException>(() => AsUserAAsync(s => s.DeleteItemAsync(listId, itemId)));
    }
}
