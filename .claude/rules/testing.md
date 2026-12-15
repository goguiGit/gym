---
paths:
  - "tests/**"
---

# Testing

One project, `tests/GymMarket.Api.Tests`: xUnit 2, with Shouldly as the only assertion library and no mocking library.

## Commands

```
dotnet test                                                                              # all tests
dotnet test --filter "FullyQualifiedName~ExerciseSearchTests"                            # one class
dotnet test --filter "FullyQualifiedName~Update_keeps_provenance_of_imported_exercise"   # one test by name
```

`--filter "Name=..."` matches no test with this runner. Use `FullyQualifiedName~`.

## Database

- The tests need SQL Server LocalDB. `ApiFactory` points the API at the database `GymMarket_Tests`, deletes it and applies the migrations once per test run. The API does not migrate by itself here, because the environment is `Testing`.
- The database name is fixed. Two test runs at the same time, for example in two worktrees, delete each other's database: run one at a time.
- `ImageProcessorTests`, `HtmlTextTests` and `ArchitectureTests` are plain unit tests and do not open the database.
- `ArchitectureTests` reads the assemblies each project references and fails when a layer depends on one it must not know, for example Application on EF Core. It also fails when a request does not return `Result` or `Result<T>`.

## How a test is written

- Tests call the API over HTTP. `ApiFactory : WebApplicationFactory<Program>` is shared by every class marked `[Collection("api")]`, so those classes also run one after another.
- The exception is `WgerImporterTests`: the import has no endpoint, so it builds `ImportWgerExercisesCommandHandler` with the real repositories inside `factory.WithDbAsync`, and a `WgerClient` over `FakeWgerHandler`.
- A class that reads or writes exercises implements `IAsyncLifetime` and calls `factory.ResetAsync()` in `InitializeAsync`. It deletes every exercise with its media; the seeded muscles and equipment stay.
- `factory.CreateClient()` is anonymous. `await factory.CreateAdminClientAsync()` is signed in as the admin.
- `factory.WithDbAsync(db => ...)` seeds or reads rows through `GymMarketDbContext`.
- A test name is a sentence with underscores that states the behaviour: `Search_ignores_accents_and_case`, `Create_rejects_a_gif_sent_as_photo`, `Unknown_media_returns_404`.
- Arrange, act and assert are separated by one blank line, without comments.
- Assert the exact Spanish message under its camel-case field key: `errors["name"].ShouldBe(["El nombre es obligatorio."])`.

## Helpers

- `TestData`: `AddExerciseAsync` saves an exercise (defaults: muscle 10 and equipment 3 from the seed), `Media` builds a media row, and `Json` reads API responses (enums arrive as strings).
- `TestForms.Exercise(...)` builds a valid multipart form; pass `null` to leave a field out. Chain `.WithPhoto`, `.WithGif` and `.WithRemoved` to add files and to remove media.
- `TestImages` creates PNG, GIF and JPEG images in memory, so the tests need no image files.
- `FakeWgerHandler` answers the wger URLs from `Fixtures/wger-*.json` (two exercise pages and the license list), returns a generated PNG for `https://wger.de/media/...` unless the URL ends in `missing.png`, and 404 for anything else. The tests never call wger.
- `Kestrel_reads_the_largest_upload_the_limits_allow` in `ExerciseWriteTests.cs` is the only test on real Kestrel: it creates its own `ApiFactory` with `UseKestrel(0)`, because TestServer ignores Kestrel's request size limit. Do the same for any test that depends on a Kestrel limit.
