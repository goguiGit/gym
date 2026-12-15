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
- Features are `Exercises` and `Lookups`. Names to imitate: `SearchExercises`, `GetExercise`, `ExerciseMediaExists`, `GetMuscles` (queries); `CreateExercise`, `UpdateExercise`, `DeleteExercise`, `ImportWgerExercises` (commands).
- Create and update share their fields, rules and mapping in `UseCases/Exercises/Commands/` (`ExerciseCommand`, `ExerciseCommandValidator<TCommand>`, `ExerciseCommandMapper`, `ExerciseLimits`). Each use case folder still has its own sealed command, handler and validator.
- A type that only one use case needs stays in that use case's folder (`ImportWgerExercises/Models/`, `ImportWgerExercises/HtmlText.cs`). `Models/` at the root of Application is for DTOs that several use cases share.
- Name the properties of a command after the fields of the web form (`MainMuscleId` for `mainMuscleId`): the key of a validation error is the property name in camel case, and the form looks errors up by field name.
- Handlers and validators need no registration: `AddApplicationServices` finds them by scanning the assembly. A validator must be `public`: the scan skips internal types, and a skipped validator fails silently.
- Check `src/GymMarket.Application/GlobalUsings.cs` before adding a `using`.
