using ZentriRad.Application.Common.Exceptions;
using ZentriRad.Application.Features.TodoLists.Dtos;
using ZentriRad.Domain.Entities;

using static ZentriRad.Application.FunctionalTests.Testing;

namespace ZentriRad.Application.FunctionalTests.Features.TodoLists;

public class SetTodoItemCompletedTests : BaseTestFixture
{
    private static async Task<(int ListId, int ItemId)> CreateListWithItemAsync()
    {
        var listId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Lista" }));
        var itemId = await AsUserAAsync(s => s.AddItemAsync(listId, new AddTodoItemRequest { Title = "Tarea" }));
        return (listId, itemId);
    }

    [Test]
    public async Task ShouldCompleteAndReopenItem()
    {
        var (listId, itemId) = await CreateListWithItemAsync();
        var completedAt = new DateTimeOffset(2026, 12, 8, 9, 30, 0, TimeSpan.Zero);
        Clock.Now = completedAt;

        await AsUserAAsync(s => s.SetItemCompletedAsync(listId, itemId, new SetTodoItemCompletedRequest { IsCompleted = true }));

        var completed = (await AsUserAAsync(s => s.GetListAsync(listId))).Items.Single();
        Assert.That(completed.IsCompleted, Is.True);
        Assert.That(completed.CompletedAt, Is.EqualTo(completedAt));

        await AsUserAAsync(s => s.SetItemCompletedAsync(listId, itemId, new SetTodoItemCompletedRequest { IsCompleted = false }));

        var reopened = (await AsUserAAsync(s => s.GetListAsync(listId))).Items.Single();
        Assert.That(reopened.IsCompleted, Is.False);
        Assert.That(reopened.CompletedAt, Is.Null);
    }

    [Test]
    public async Task ShouldKeepCompletedAtWhenCompletedTwice()
    {
        var (listId, itemId) = await CreateListWithItemAsync();
        var firstTime = new DateTimeOffset(2026, 12, 8, 9, 30, 0, TimeSpan.Zero);
        Clock.Now = firstTime;
        await AsUserAAsync(s => s.SetItemCompletedAsync(listId, itemId, new SetTodoItemCompletedRequest { IsCompleted = true }));

        Clock.Now = firstTime.AddHours(5);
        await AsUserAAsync(s => s.SetItemCompletedAsync(listId, itemId, new SetTodoItemCompletedRequest { IsCompleted = true }));

        var item = (await AsUserAAsync(s => s.GetListAsync(listId))).Items.Single();
        Assert.That(item.IsCompleted, Is.True);
        Assert.That(item.CompletedAt, Is.EqualTo(firstTime));
    }

    [Test]
    public async Task ShouldRejectMissingItem()
    {
        var (listId, _) = await CreateListWithItemAsync();

        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserAAsync(s => s.SetItemCompletedAsync(listId, 99999, new SetTodoItemCompletedRequest { IsCompleted = true })));
    }

    [Test]
    public async Task ShouldRejectItemFromAnotherList()
    {
        var (_, itemId) = await CreateListWithItemAsync();
        var otherListId = await AsUserAAsync(s => s.CreateListAsync(new CreateTodoListRequest { Title = "Otra" }));

        await Assert.ThrowsAsync<NotFoundException>(
            () => AsUserAAsync(s => s.SetItemCompletedAsync(otherListId, itemId, new SetTodoItemCompletedRequest { IsCompleted = true })));
    }
}
