using Microsoft.Extensions.Hosting;
using ZentriRad.Application.Features.TodoLists.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplication(this IHostApplicationBuilder builder)
    {
        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        builder.Services.AddScoped<ITodoListService, TodoListService>();
    }
}
