---
paths:
  - "src/**"
---

# Architecture

## Layers

| Project | References | Holds |
|---|---|---|
| `GymMarket.Domain` | nothing | `Entities/` and `Enums/`, one type per file |
| `GymMarket.Application` | Domain | `UseCases/`, `Interfaces/`, `Models/` (DTOs shared across use cases), `Services/`, `Exceptions/`, `Behaviors/ValidationBehavior.cs` |
| `GymMarket.Infrastructure` | Application | `GymMarketDbContext.cs`, `SeedData.cs`, `Migrations/`, `Repositories/`, `Services/` (`ImageProcessor`, `WgerClient`) |
| `GymMarket.Api` | Application, Infrastructure | `Program.cs`, endpoint classes in `Features/{Feature}/`, `Extensions/ResultExtensions.cs` |

- Application declares what it needs in `Interfaces/` (`Repositories/I{Entity}Repository.cs`, `IUnitOfWork`, `IImageProcessor`, `IWgerClient`) and Infrastructure implements it. Application cannot see `GymMarketDbContext`.
- Application and Infrastructure each register their own services in `Extensions/DependencyInjectionExtensions.cs`: `AddApplicationServices`, and `AddInfrastructureServices` with `MigrateDatabase`.
- Admin login is not a use case: cookie authentication stays in `src/GymMarket.Api/Features/Auth`.
- The compiler does not enforce these rules, because packages flow in through project references. `ArchitectureTests` does: Domain references only `System.*`; Application neither EF Core nor `Microsoft.AspNetCore.*` (hence `UploadedImage` instead of `IFormFile`); Api no EF Core type (hence `MigrateDatabase` in Infrastructure).

## Request flow

- An endpoint builds the request, calls `mediator.Send` and returns `result.ToResults()`. Only HTTP details stay in the endpoint, such as the upload size limit and the `ETag` of the media endpoint.
- Every request returns Ardalis.Result `Result` or `Result<T>`. Not found and invalid input are results, never exceptions.
- `ValidationBehavior` runs the validators before the handler and turns their failures into `Result.Invalid`. It only joins the pipeline of a request that returns `Result` or `Result<T>`: for any other return type the container leaves it out, the validators never run and nothing fails. `ArchitectureTests` rejects such a request.
- `ResultExtensions.ToResults` turns the result into the HTTP response. It maps `Ok`, `NoContent`, `NotFound` and `Invalid`; any other status throws, so add its arm before a handler returns it. It camel-cases the keys of validation errors, because the web form shows each error under the field with that name (`mainMuscleId`, `photos`).

## Constraints that are easy to break

Authentication:

- Antiforgery is off on the write endpoints on purpose: the `gm_admin` cookie is `SameSite=Strict`, so other sites cannot send it. If you relax `SameSite`, add antiforgery. See `src/GymMarket.Api/Features/Exercises/ExerciseWriteEndpoints.cs`.
- Cookie authentication answers 401 and 403 instead of redirecting (`src/GymMarket.Api/Program.cs`). The web reads 401 as "not signed in".
- With no `Admin:*` secrets, every login returns 401.
- CLI verbs in `Program.cs`: `hash-password` returns before the host is built; `import-wger` runs the import and returns without starting the web server.

Media:

- Photos, GIFs and thumbnails live only in `ExerciseMedia.Content`, never on disk or as external URLs. This is a product requirement (spec in `docs/superpowers/specs/`).
- Queries for lists and details must not read `ExerciseMedia.Content`. The bytes leave only through `GET /api/media/{id}`.
- A media row is never updated: an edit deletes rows and adds new ones. That is why the media id works as the `ETag` and browsers cache it for a year (`src/GymMarket.Api/Features/Media/MediaEndpoints.cs`).
- The thumbnail is its own row (`MediaKind.Thumbnail`). Rebuild it after every change of photos or GIF: from the first photo by `SortOrder`, else from the first frame of the GIF.
- `ImageSignature` (`src/GymMarket.Application/Services/`) finds the format from magic bytes, never from the file name or the content type. `src/GymMarket.Infrastructure/Services/ImageProcessor.cs` pins the decoder to that format so that ImageMagick cannot be led into coders such as SVG or MSL, and rejects oversized canvases (decompression bombs).
- Photos are stored only as shrunk JPEG without metadata (phone photos carry GPS). GIFs are stored as uploaded, so each one is decoded once to reject a truncated file.
- The upload limits (5 photos of 20 MB, one GIF of 10 MB) live in `ExerciseLimits` (`src/GymMarket.Application/UseCases/Exercises/Commands/`). The numbers are also written out in the Spanish messages (`ExerciseLimits.TooManyPhotos`, `ExerciseCommandValidator.cs`), in `src/GymMarket.Web/src/pages/ExerciseFormPage.tsx` (constants, messages and legends) and in `ExerciseWriteTests.cs`; the importer has its own `MaxPhotos` in `ImportWgerExercisesCommandHandler.cs`. The request size limit in `ExerciseWriteEndpoints.cs` is computed from `ExerciseLimits`. Change them together.
- `ExerciseWriteEndpoints.cs` reads at most one photo and one byte more than the limits allow: enough for the validator to reject the upload, without holding an oversized one in memory.

wger import:

- URLs inside wger answers (next page, images) are data. `src/GymMarket.Infrastructure/Services/WgerClient.cs` refuses any URL outside `https://wger.de`.
- `ImportWgerExercises` saves once per exercise, so a failure later in the run keeps what was already imported. A failed image is skipped; a failed page stops the run.
- Provenance (`Source`, `SourceId`, `SourceUrl`, `License`, `LicenseAuthor`) is written when the exercise is created and never by `UpdateExercise`: an edited wger exercise is an adaptation that still credits its author.
- The import converts wger's HTML descriptions to plain text, and the web never renders a description as HTML.

Data:

- The import maps wger's muscle and equipment ids through the `WgerId` column (`GetIdsByWgerIdAsync`), not through `Id`; in `SeedData` the two are equal only by convention. A row that wger exercises should map to needs a `WgerId`; a row of our own leaves it null. An exercise without equipment falls back to the row with `WgerId = 7`. The rows are seeded with `HasData`: a change needs a migration.
- Enums are stored as strings in the database and sent as strings in JSON. Renaming a member breaks stored rows and `src/GymMarket.Web/src/types.ts`.
- Search ignores accents and case because of the `Latin1_General_CI_AI` collation on `Exercise.Name` (`GymMarketDbContext`), not because of code.
- Read the connection string inside the `AddDbContext` callback of `AddInfrastructureServices`. The tests replace it after the services are registered; an earlier read would run the tests, which drop their database, against `GymMarket`.

## Web (`src/GymMarket.Web`)

- `src/api.ts` is the only module that calls `fetch`, and `src/types.ts` copies the API models by hand. Change both together with the API.
- Calls use relative `/api` URLs through the Vite proxy (`vite.config.ts`), so the browser sees one origin: `fetch` sends the `gm_admin` cookie without `credentials: 'include'`, and the API needs no CORS setup.
- Imports keep the `.ts` or `.tsx` extension and type-only imports use `import type` (`verbatimModuleSyntax` in `tsconfig.app.json`).
- There are no frontend tests: `npm run build` and `npm run lint` are the only checks.
