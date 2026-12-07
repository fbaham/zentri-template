using ZentriRad.Application.Features.TodoLists.Dtos;

namespace ZentriRad.Application.Features.TodoLists.Validation;

public class RenameTodoListRequestValidator : AbstractValidator<RenameTodoListRequest>
{
    public RenameTodoListRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}
