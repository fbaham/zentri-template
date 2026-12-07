using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Features.TodoLists.Dtos;
using ZentriRad.Domain.Entities;

using static ZentriRad.Application.FunctionalTests.Testing;

namespace ZentriRad.Application.FunctionalTests.Features.TodoLists;

public class TodoListIsolationTests : BaseTestFixture
{
    [Test]
    public async Task ShouldNotSeeAnotherUsersList()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Privada" }));
        var itemId = await AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "Secreto" }));

        await Assert.ThrowsAsync<NotFoundException>(() => AsUserBAsync(s => s.GetListAsync(listId)));
        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserBAsync(s => s.RenameListAsync(listId, new RenameTodoListRequest { Title = "Hackeada" })));
        await Assert.ThrowsAsync<NotFoundException>(() => AsUserBAsync(s => s.DeleteListAsync(listId)));
        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserBAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "Intruso" })));
        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserBAsync(s => s.SetItemCompletedAsync(listId, itemId, new SetTodoItemCompletedRequest { IsCompleted = true })));
        await Assert.ThrowsAsync<NotFoundException>(() => AsUserBAsync(s => s.DeleteItemAsync(listId, itemId)));

        var list = await AsUserAAsync(s => s.GetListAsync(listId));
        Assert.That(list.Title, Is.EqualTo("Privada"));
        Assert.That(list.Items, Has.Count.EqualTo(1));
        Assert.That(list.Items[0].IsCompleted, Is.False);
    }

    [Test]
    public async Task ShouldListOnlyOwnLists()
    {
        await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "De A" }));
        await AsUserBAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "De B" }));

        var forA = await AsUserAAsync(s => s.GetListsAsync());
        var forB = await AsUserBAsync(s => s.GetListsAsync());

        Assert.That(forA.Select(x => x.Title), Is.EqualTo(new[] { "De A" }));
        Assert.That(forB.Select(x => x.Title), Is.EqualTo(new[] { "De B" }));
    }

    [Test]
    public async Task ShouldRejectUserWithoutIdOnEveryOperation()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => AsUserAsync(null, s => s.GetListsAsync()));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => AsUserAsync(null, s => s.GetListAsync(listId)));
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => AsUserAsync(null, s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "X" })));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => AsUserAsync(null, s => s.DeleteListAsync(listId)));
    }
}
