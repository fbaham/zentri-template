using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Validation;

public class AddTodoItemRequestValidator : AbstractValidator<AddTodoItemRequest>
{
    public AddTodoItemRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
    }
}
