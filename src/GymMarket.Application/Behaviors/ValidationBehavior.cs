using System.Reflection;
using FluentValidation;

namespace GymMarket.Application.Behaviors;

// Every request must return Result or Result<T>: a failed validation becomes Result.Invalid, never an exception.
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Ardalis.Result.IResult
{
    private static readonly MethodInfo Invalid = typeof(TResponse).GetMethod(
        nameof(Result.Invalid), BindingFlags.Public | BindingFlags.Static, [typeof(List<ValidationError>)])
        ?? throw new InvalidOperationException($"{typeof(TResponse).Name} has no static Invalid that takes the validation errors.");

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);
        var errors = new List<ValidationError>();
        // One at a time: validators may share a scoped database context, which allows no concurrent queries.
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            errors.AddRange(result.Errors.Select(x => new ValidationError { Identifier = x.PropertyName, ErrorMessage = x.ErrorMessage }));
        }

        return errors.Count == 0
            ? await next(cancellationToken)
            : (TResponse)Invalid.Invoke(null, [errors])!;
    }
}
