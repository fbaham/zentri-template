using FluentValidation.Results;

namespace ZentriRad.Application.Common.Exceptions;

public class ValidationException : Exception
{
    public ValidationException()
        : base("Se produjeron uno o más errores de validación.")
    {
        Errors = [];
    }

    public ValidationException(IEnumerable<ValidationError> errors)
        : this()
    {
        Errors = errors.ToList();
    }

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : this(failures.Select(f => new ValidationError(f.PropertyName, f.ErrorMessage)))
    {
    }

    public IReadOnlyList<ValidationError> Errors { get; }
}

public sealed record ValidationError(string PropertyName, string Message);
