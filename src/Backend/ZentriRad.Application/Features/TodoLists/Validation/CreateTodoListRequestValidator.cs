using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Validation;

public class CreateTodoListRequestValidator : AbstractValidator<CreateTodoListRequest>
{
    public CreateTodoListRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}
