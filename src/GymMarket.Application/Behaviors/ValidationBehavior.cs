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
        ?? throw new InvalidOperationException($"{typeof(TResponse).Name} has no static Invalid(List<ValidationError>).");

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(x => x.ValidateAsync(context, cancellationToken)));
        var errors = results.SelectMany(x => x.Errors)
            .Select(x => new ValidationError { Identifier = x.PropertyName, ErrorMessage = x.ErrorMessage })
            .ToList();

        return errors.Count == 0
            ? await next(cancellationToken)
            : (TResponse)Invalid.Invoke(null, [errors])!;
    }
}
