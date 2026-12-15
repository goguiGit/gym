---
paths:
  - "src/**/UseCases/**"
---

# Use case naming

One use case is one folder: `src/GymMarket.Application/UseCases/{Feature}/{Commands|Queries}/{UseCase}/`.

| File | Content |
|---|---|
| `{UseCase}Command.cs` or `{UseCase}Query.cs` | A `sealed record` implementing MediatR `IRequest<Result>` or `IRequest<Result<T>>` |
| `{UseCase}CommandHandler.cs` or `{UseCase}QueryHandler.cs` | The handler, always in its own file |
| `{UseCase}CommandValidator.cs` (optional) | A FluentValidation `AbstractValidator<{UseCase}Command>` |

- The namespace equals the folder path: `UseCases/Exercises/Queries/GetExercise/GetExerciseQuery.cs` is in `GymMarket.Application.UseCases.Exercises.Queries.GetExercise`.
- A use case that only reads is a query. One that writes is a command.
- Features are `Exercises` and `Lookups`. Names to imitate: `SearchExercises`, `GetExercise`, `ExerciseMediaExists`, `GetMuscles` (queries); `CreateExercise`, `DeleteExercise`, `ImportWgerExercises` (commands).
- Name the properties of a command after the fields of the web form (`MainMuscleId` for `mainMuscleId`): the key of a validation error is the property name in camel case, and the form looks errors up by field name.
- Handlers and validators need no registration: `AddApplicationServices` finds them by scanning the assembly.
- Check `src/GymMarket.Application/GlobalUsings.cs` before adding a `using`.
