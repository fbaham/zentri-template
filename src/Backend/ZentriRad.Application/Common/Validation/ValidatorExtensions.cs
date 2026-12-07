namespace ZentriRad.Application.Common.Validation;

public static class ValidatorExtensions
{
    public static async Task ValidateRequestAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
        {
            throw new Exceptions.ValidationException(result.Errors);
        }
    }
}
