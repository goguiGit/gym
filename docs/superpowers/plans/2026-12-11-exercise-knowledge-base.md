# Gym Market v1 — Exercise Knowledge Base Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A local web app holding a gym exercise knowledge base (exercises, photos and GIFs in SQL Server), filled by a wger import and completed by an admin, searchable by anyone.

**Architecture:** ASP.NET Core 10 minimal-API backend with EF Core on SQL Server LocalDB; media bytes live in an `ExerciseMedia` table and are streamed by id. A console command in the same project imports wger. A Vite + React + TypeScript site talks to the API through the Vite dev proxy.

**Tech Stack:** .NET 10, EF Core 10 (SqlServer), Magick.NET-Q8-AnyCPU, Microsoft.Extensions.Identity.Core (password hashing), xUnit + Shouldly + Microsoft.AspNetCore.Mvc.Testing, Vite + React 19 + TypeScript + react-router 7.

**Spec:** `docs/superpowers/specs/2026-12-10-exercise-knowledge-base-design.md`

## Global Constraints

- SDK pinned by `global.json` to `10.0.405` (`rollForward: latestFeature`); every project targets `net10.0`.
- Database: `(localdb)\MSSQLLocalDB`, database `GymMarket`; tests use `GymMarket_Tests`.
- Media bytes only in `ExerciseMedia.Content` (`varbinary(max)`): never on disk, never as an external URL.
- `Exercise.Name` collation `Latin1_General_CI_AI`.
- Photos: JPEG, PNG, WebP or HEIC, ≤ 20 MB (20 × 1024 × 1024 bytes) each, ≤ 5 per exercise; stored shrunk: EXIF orientation applied, metadata stripped, longest side ≤ 1600 px, JPEG quality 85.
- GIF: ≤ 10 MB (10 × 1024 × 1024 bytes), ≤ 1 per exercise, stored as uploaded. Thumbnail: JPEG, longest side ≤ 400 px.
- File type decided by magic bytes only. Write requests capped at 115,000,000 bytes.
- Magick.NET-Q8-AnyCPU is the only image library.
- Admin credentials only in user-secrets: `Admin:UserName`, `Admin:PasswordHash`.
- UI copy in Spanish; code, identifiers and comments in English.
- xUnit + Shouldly (only assertion library). Frontend: no test suite; `npm run build` must pass.
- wger: base `https://wger.de/api/v2/`, user agent `GymMarket-importer`, language ids `es = 4`, `en = 2`.
- API listens on `http://localhost:5080`; Vite dev server on `5173` proxies `/api` there.
- Git: conventional commits straight on `main`, no `AB#`; each message ends with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. CRLF line endings via `.gitattributes`.

## Review Focus

- Search text containing `%` or `_`, or typed without accents or in capitals: `%` matches nothing special, "ELEVACION" finds "Elevación" (Task 2).
- A file with valid JPEG magic bytes but corrupt content: 400 with a Spanish field error, never 500 (Task 5).
- An edit that would leave more than 5 photos (4 existing + 2 new): 400, nothing saved (Task 5).
- A wger exercise referencing a muscle or equipment id missing from our seed, or with no equipment: imported, unknown ids ignored, equipment "Peso corporal" (Task 6).
- A wger image that returns 404: the exercise is imported without it and the run goes on (Task 6).

## File Structure

```
global.json, GymMarket.slnx, .gitattributes, .gitignore, README.md
.config/dotnet-tools.json                      dotnet-ef local tool
src/GymMarket.Api/
  Program.cs                                   services, endpoints, CLI dispatch
  Data/GymMarketDbContext.cs, Data/Entities.cs, Data/SeedData.cs, Data/Migrations/
  Features/Lookups/LookupEndpoints.cs          GET muscles / equipment
  Features/Exercises/ExerciseDtos.cs           response records
  Features/Exercises/ExerciseQueryEndpoints.cs GET list / detail
  Features/Exercises/ExerciseWriteEndpoints.cs POST / PUT / DELETE
  Features/Exercises/ExerciseFormReader.cs     multipart parsing + validation
  Features/Media/MediaEndpoints.cs             GET /api/media/{id}
  Features/Auth/AuthEndpoints.cs, Features/Auth/AdminOptions.cs
  Media/ImageProcessor.cs, Media/ThumbnailUpdater.cs
  Import/HtmlText.cs, Import/Wger/WgerClient.cs, Import/Wger/WgerModels.cs, Import/Wger/WgerImporter.cs
tests/GymMarket.Api.Tests/
  ApiFactory.cs, TestImages.cs, TestForms.cs, *Tests.cs, Fixtures/wger-*.json, FakeWgerHandler.cs
src/GymMarket.Web/                             Vite React app
```

---

### Task 1: Solution scaffold, lookup lists and test harness

**Files:**
- Create: `global.json`, `GymMarket.slnx`, `.gitattributes`, `README.md`, `.config/dotnet-tools.json`
- Modify: `.gitignore` (append `bin/`, `obj/`, `.vs/`, `*.user`, `TestResults/`, `node_modules/`, `dist/`)
- Create: `src/GymMarket.Api/{GymMarket.Api.csproj, Program.cs, appsettings.json, Properties/launchSettings.json}`
- Create: `src/GymMarket.Api/Data/{GymMarketDbContext.cs, Entities.cs, SeedData.cs, Migrations/}`
- Create: `src/GymMarket.Api/Features/Lookups/LookupEndpoints.cs`
- Create: `tests/GymMarket.Api.Tests/{GymMarket.Api.Tests.csproj, ApiFactory.cs, LookupEndpointsTests.cs}`

**Interfaces:**
- Produces: `GymMarketDbContext` with `DbSet<Muscle> Muscles`, `DbSet<Equipment> Equipment`; entities `Muscle { int Id; string Name; int? WgerId }`, `Equipment { int Id; string Name; int? WgerId }`; `public record LookupItem(int Id, string Name)`; `public partial class Program;`; connection string name `GymMarket`.
- Produces (tests): `ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime` in xUnit collection `"api"` (`[Collection("api")]` on every test class), with `Task ResetAsync()` (deletes all exercises) and `Task<T> WithDbAsync<T>(Func<GymMarketDbContext, Task<T>> action)`. Uses environment `Testing`, connection string to `GymMarket_Tests`, and in `InitializeAsync` runs `EnsureDeletedAsync` + `MigrateAsync`.

- [ ] **Step 1: Commit the existing docs if they are still uncommitted** (`git status`; the user may have committed them from the Changes tab). Message: `docs: add exercise knowledge base v1 design and plan`.
- [ ] **Step 2: Scaffold**
  `dotnet new globaljson --sdk-version 10.0.405 --roll-forward latestFeature`, `dotnet new sln -n GymMarket` (produces `.slnx`), `dotnet new webapi -n GymMarket.Api -o src/GymMarket.Api -f net10.0`, `dotnet new xunit -n GymMarket.Api.Tests -o tests/GymMarket.Api.Tests -f net10.0`, add both to the solution, reference the API from the tests, add packages `Microsoft.EntityFrameworkCore.SqlServer` + `Microsoft.EntityFrameworkCore.Design` (API) and `Shouldly` + `Microsoft.AspNetCore.Mvc.Testing` (tests), `dotnet new tool-manifest` + `dotnet tool install dotnet-ef`. Delete the template's weather sample. `.gitattributes`: `* text=auto eol=crlf`. Launch profile `http` on `http://localhost:5080` only.
- [ ] **Step 3: Write the failing tests** in `LookupEndpointsTests.cs`

```csharp
[Fact] public async Task Muscles_are_the_seeded_spanish_list_sorted_by_name()
{
    var muscles = await client.GetFromJsonAsync<List<LookupItem>>("/api/muscles");
    muscles!.Count.ShouldBe(15);
    muscles[0].Name.ShouldBe("Bíceps");
    muscles[^1].Name.ShouldBe("Tríceps");
    muscles.ShouldContain(m => m.Id == 10 && m.Name == "Cuádriceps");
}
[Fact] public async Task Equipment_includes_bodyweight()
{
    var equipment = await client.GetFromJsonAsync<List<LookupItem>>("/api/equipment");
    equipment!.Count.ShouldBe(12);
    equipment.ShouldContain(e => e.Id == 7 && e.Name == "Peso corporal");
}
```

- [ ] **Step 4: Run** `dotnet test` → FAIL (404 on `/api/muscles`).
- [ ] **Step 5: Implement** entities, `GymMarketDbContext` (unique index on `Name` and on `WgerId` for both tables), `SeedData` via `HasData` with `Id = WgerId` and these exact names, `LookupEndpoints.MapLookupEndpoints(this IEndpointRouteBuilder app)` returning lists ordered by `Name`. `Program.cs`: register the context with `GetConnectionString("GymMarket")`, apply migrations at startup when `IsDevelopment()`, map endpoints, end with `public partial class Program;`. Then `dotnet ef migrations add InitialLookups -p src/GymMarket.Api -o Data/Migrations`.

| wger id | Muscle name | | wger id | Equipment name |
|---|---|---|---|---|
| 1 | Bíceps | | 1 | Barra |
| 2 | Deltoides anterior | | 2 | Barra Z |
| 3 | Serrato anterior | | 3 | Mancuerna |
| 4 | Pectoral | | 4 | Colchoneta |
| 5 | Tríceps | | 5 | Fitball |
| 6 | Recto abdominal | | 6 | Barra de dominadas |
| 7 | Gemelos | | 7 | Peso corporal |
| 8 | Glúteos | | 8 | Banco |
| 9 | Trapecio | | 9 | Banco inclinado |
| 10 | Cuádriceps | | 10 | Kettlebell |
| 11 | Isquiotibiales | | 11 | Banda elástica |
| 12 | Dorsal ancho | | 12 | Polea |
| 13 | Braquial | | | |
| 14 | Oblicuos | | | |
| 15 | Sóleo | | | |

- [ ] **Step 6: Run** `dotnet test` → PASS (2 tests).
- [ ] **Step 7: README** with prerequisites (.NET 10 SDK, Node, LocalDB) and `dotnet run --project src/GymMarket.Api`.
- [ ] **Step 8: Commit** `chore: scaffold API with muscle and equipment lists`.

---

### Task 2: Exercise model, search, detail and media streaming

**Files:**
- Modify: `src/GymMarket.Api/Data/{Entities.cs, GymMarketDbContext.cs}`, `Program.cs`
- Create: `src/GymMarket.Api/Features/Exercises/{ExerciseDtos.cs, ExerciseQueryEndpoints.cs}`, `src/GymMarket.Api/Features/Media/MediaEndpoints.cs`, migration `AddExercises`
- Create: `tests/GymMarket.Api.Tests/{ExerciseSearchTests.cs, ExerciseDetailTests.cs, MediaEndpointsTests.cs}`

**Interfaces:**
- Produces entities (enums stored as strings):
  - `enum ExerciseLevel { Beginner, Intermediate, Advanced }`, `enum ExerciseSource { Manual, Wger }`, `enum MediaKind { Photo, Gif, Thumbnail }`
  - `Exercise { int Id; string Name (≤200, collation Latin1_General_CI_AI); string? Description; string Language ("es"|"en", ≤2); int? MainMuscleId; Muscle? MainMuscle; int EquipmentId; Equipment Equipment; ExerciseLevel? Level; ExerciseSource Source; int? SourceId; string? SourceUrl; string? License; string? LicenseAuthor; DateTime CreatedAt; DateTime UpdatedAt; List<ExerciseSecondaryMuscle> SecondaryMuscles; List<ExerciseMedia> Media }`
  - `ExerciseSecondaryMuscle { int ExerciseId; int MuscleId; Muscle Muscle }` (composite key)
  - `ExerciseMedia { int Id; int ExerciseId; MediaKind Kind; string ContentType; byte[] Content; int SizeBytes; int SortOrder; string? SourceUrl; string? License; string? LicenseAuthor }` (cascade delete from `Exercise`)
  - Unique index (`Source`, `SourceId`) filtered `[SourceId] IS NOT NULL`.
- Produces DTOs (`ExerciseDtos.cs`), JSON enums as strings (`JsonStringEnumConverter` in `ConfigureHttpJsonOptions`):
  - `PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)`
  - `ExerciseListItem(int Id, string Name, string? MainMuscle, string Equipment, ExerciseLevel? Level, string Language, int? ThumbnailId)`
  - `MediaInfo(int Id, string? License, string? LicenseAuthor, string? SourceUrl)`
  - `ProvenanceInfo(ExerciseSource Source, string? SourceUrl, string? License, string? LicenseAuthor)`
  - `ExerciseDetail(int Id, string Name, string? Description, string Language, LookupItem? MainMuscle, IReadOnlyList<LookupItem> SecondaryMuscles, LookupItem Equipment, ExerciseLevel? Level, IReadOnlyList<MediaInfo> Photos, MediaInfo? Gif, int? ThumbnailId, ProvenanceInfo Provenance)`
  - `static Task<ExerciseDetail?> ExerciseQueryEndpoints.LoadDetailAsync(GymMarketDbContext db, int id)` (reused by Task 5)
- Produces (tests): `TestData.AddExerciseAsync(GymMarketDbContext db, string name, int? mainMuscleId = 10, int equipmentId = 3, int[]? secondary = null, params ExerciseMedia[] media)` returning the saved `Exercise`.

- [ ] **Step 1: Write the failing tests**

```csharp
// ExerciseSearchTests
[Fact] Search_ignores_accents_and_case()          // seed "Elevación lateral", "Sentadilla"; GET ?q=ELEVACION → Items.Single().Name == "Elevación lateral"
[Fact] Search_treats_wildcards_literally()        // seed "Sentadilla"; ?q=%  and ?q=_  → Total == 0
[Fact] Muscle_filter_matches_main_or_secondary()  // A main 10, B secondary [10], C main 1; ?muscleId=10 → names {A, B}
[Fact] Equipment_filter_keeps_only_that_equipment() // A equipment 3, B equipment 1; ?equipmentId=3 → {A}
[Fact] Results_are_paged_by_20_ordered_by_name()  // 25 seeded "Ej 01".."Ej 25"; ?page=2 → Items.Count 5, Total 25, Page 2, PageSize 20, first "Ej 21"
[Fact] Item_thumbnail_id_is_the_thumbnail_media()  // exercise with Photo + Thumbnail → ThumbnailId == thumbnail.Id; exercise without media → null
// ExerciseDetailTests
[Fact] Detail_lists_photos_by_sort_order_gif_and_provenance() // photos SortOrder 1 then 0, a Gif, Source Wger, License "CC-BY-SA 4" → Photos[0] is SortOrder 0, Gif not null, Provenance.License "CC-BY-SA 4"
[Fact] Unknown_exercise_returns_404()
// MediaEndpointsTests
[Fact] Media_returns_bytes_type_and_cache_headers() // bytes equal, Content-Type image/jpeg, ETag "\"{id}\"", Cache-Control contains "immutable"
[Fact] Media_with_matching_etag_returns_304()
[Fact] Unknown_media_returns_404()
```

- [ ] **Step 2: Run** `dotnet test` → FAIL (404s).
- [ ] **Step 3: Implement** entities and mapping, then `dotnet ef migrations add AddExercises`.
  `GET /api/exercises?q=&muscleId=&equipmentId=&page=`: page < 1 → 1, size 20, order `Name` then `Id`; text filter `EF.Functions.Like(e.Name, "%" + escaped + "%", "\\")` where `escaped` prefixes `\`, `%`, `_` and `[` with `\` (the column collation gives accent/case insensitivity); muscle filter `e.MainMuscleId == m || e.SecondaryMuscles.Any(s => s.MuscleId == m)`. Project with `Select` so `Content` is never read.
  `GET /api/exercises/{id}` → `LoadDetailAsync` (projection, no bytes) or 404.
  `GET /api/media/{id}`: `If-None-Match` equal to `"\"{id}\""` → 304; else bytes with `ContentType`, `ETag`, `Cache-Control: public, max-age=31536000, immutable`; 404 when missing.
- [ ] **Step 4: Run** `dotnet test` → PASS.
- [ ] **Step 5: Commit** `feat: add exercise search, detail and media endpoints`.

---

### Task 3: Image processing

**Files:**
- Create: `src/GymMarket.Api/Media/{ImageProcessor.cs, ThumbnailUpdater.cs}`
- Create: `tests/GymMarket.Api.Tests/{TestImages.cs, ImageProcessorTests.cs}`

**Interfaces:**
- Produces `public enum ImageKind { Jpeg, Png, WebP, Heic, Gif }`, `public sealed class InvalidImageException : Exception`.
- Produces `ImageProcessor` (singleton): `static ImageKind? Detect(ReadOnlySpan<byte> header)`, `byte[] ShrinkPhoto(byte[] data)`, `byte[] MakeThumbnail(byte[] data)`, `void EnsureReadable(byte[] data)`. The last three throw `InvalidImageException` when Magick cannot decode.
- Produces `ThumbnailUpdater(ImageProcessor images)` (singleton): `void Refresh(Exercise exercise)` — with `exercise.Media` loaded including `Content`, removes existing `Thumbnail` rows and adds one made from the lowest-`SortOrder` photo, else the GIF, else none.
- Produces (tests) `TestImages.Png(int w, int h)`, `TestImages.Gif(int w, int h, int frames)`, `TestImages.JpegWithExif(int w, int h, ushort orientation)`, `TestImages.Size(byte[] data) → (int W, int H)`.

Magic bytes: JPEG `FF D8 FF`; PNG `89 50 4E 47 0D 0A 1A 0A`; GIF `GIF87a` / `GIF89a`; WebP `RIFF` at 0 and `WEBP` at 8; HEIC `ftyp` at 4 with brand at 8 in {`heic`, `heix`, `hevc`, `hevx`, `mif1`, `msf1`}.

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory, MemberData(nameof(Headers))] Detect_recognizes_formats_by_magic_bytes(byte[] header, ImageKind? expected) // incl. "hello" → null
[Fact] ShrinkPhoto_caps_longest_side_at_1600_and_returns_jpeg() // Png(3000, 2000) → Detect == Jpeg, Size == (1600, 1067)
[Fact] ShrinkPhoto_does_not_upscale()                           // Png(800, 600) → (800, 600)
[Fact] ShrinkPhoto_applies_orientation_and_strips_metadata()   // JpegWithExif(200, 100, 6) → (100, 200), new MagickImage(result).GetExifProfile() is null
[Fact] ShrinkPhoto_rejects_corrupt_data()                      // [FF D8 FF] + 500 random bytes → Should.Throw<InvalidImageException>
[Fact] Thumbnail_of_a_gif_is_a_400px_jpeg_of_the_first_frame() // Gif(800, 800, 2) → Jpeg, (400, 400)
[Fact] Refresh_prefers_first_photo_then_gif()                  // photos SortOrder 1 & 0 + gif → one Thumbnail; remove photos, Refresh → still one Thumbnail
```

- [ ] **Step 2: Run** → FAIL (types missing).
- [ ] **Step 3: Implement** with Magick.NET-Q8-AnyCPU: `AutoOrient()`, `Strip()`, resize with `MagickGeometry(1600, 1600) { Greater = true }`, `Format = MagickFormat.Jpeg`, `Quality = 85`; thumbnails read only frame 0 (`new MagickImage(data)`), resize to fit 400. Wrap `MagickException` as `InvalidImageException`.
- [ ] **Step 4: Run** → PASS. HEIC decoding has no automated test (no free fixture); it is checked by hand in the final verification.
- [ ] **Step 5: Commit** `feat: add photo shrinking and thumbnail generation`.

---

### Task 4: Admin login

**Files:**
- Create: `src/GymMarket.Api/Features/Auth/{AdminOptions.cs, AuthEndpoints.cs}`; Modify: `Program.cs`, `tests/GymMarket.Api.Tests/ApiFactory.cs`
- Create: `tests/GymMarket.Api.Tests/AuthTests.cs`

**Interfaces:**
- Produces `AdminOptions { string? UserName; string? PasswordHash }` bound from section `Admin`; authorization policy name `"Admin"` (authenticated cookie user).
- Produces endpoints: `POST /api/auth/login` body `{ "userName", "password" }` → 204 + cookie, 401 on any mismatch or missing config; `POST /api/auth/logout` → 204; `GET /api/auth/me` → 200 `{ "userName" }` or 401.
- Produces CLI: `dotnet run --project src/GymMarket.Api -- hash-password <password>` prints a `PasswordHasher<string>` hash (package `Microsoft.Extensions.Identity.Core`).
- Produces (tests) `ApiFactory.AdminUser = "admin"`, `ApiFactory.AdminPassword = "test-password"` (hash computed in the factory and injected with `UseSetting`), `Task<HttpClient> CreateAdminClientAsync()`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] Login_with_right_credentials_then_me_returns_user() // 204; GET me → 200, userName "admin"
[Fact] Login_with_wrong_password_returns_401()
[Fact] Me_without_cookie_returns_401_not_redirect()       // StatusCode == Unauthorized
[Fact] Logout_ends_the_session()                          // login, logout, me → 401
```

- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** cookie auth: name `gm_admin`, `HttpOnly`, `SameSite=Strict`, `SecurePolicy=SameAsRequest`, sliding 8 h; `OnRedirectToLogin` → 401, `OnRedirectToAccessDenied` → 403. Username compared ordinally; password with `VerifyHashedPassword`. CLI dispatch in `Program.cs`: when `args[0]` is a known command, run it and exit instead of starting the web host.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: README**: `dotnet user-secrets set Admin:UserName …` / `Admin:PasswordHash "<hash-password output>"` (in `src/GymMarket.Api`).
- [ ] **Step 6: Commit** `feat: add admin cookie login`.

---

### Task 5: Create, edit and delete exercises

**Files:**
- Create: `src/GymMarket.Api/Features/Exercises/{ExerciseFormReader.cs, ExerciseWriteEndpoints.cs}`; Modify: `Program.cs`
- Create: `tests/GymMarket.Api.Tests/{TestForms.cs, ExerciseWriteTests.cs}`

**Interfaces:**
- Consumes: `ImageProcessor`, `ThumbnailUpdater` (Task 3), policy `"Admin"` (Task 4), `LoadDetailAsync` (Task 2).
- Produces endpoints in a group with `RequireAuthorization("Admin")`, `DisableAntiforgery()` (cookie is `SameSite=Strict`) and `RequestSizeLimit` 115,000,000 (also `FormOptions.MultipartBodyLengthLimit`). The form is read with `HttpRequest.ReadFormAsync()`.
  - `POST /api/exercises` → 201, `Location: /api/exercises/{id}`, body `ExerciseDetail`; `Source = Manual`.
  - `PUT /api/exercises/{id}` → 200 `ExerciseDetail`; 404 if missing. Never changes `Source`, `SourceId`, `SourceUrl`, `License`, `LicenseAuthor`.
  - `DELETE /api/exercises/{id}` → 204; 404 if missing.
- Form field names: `name`, `description`, `language`, `mainMuscleId`, `secondaryMuscleIds` (repeated), `equipmentId`, `level` (optional enum name), `photos` (files), `gif` (file), `removeMediaIds` (repeated, PUT only).
- Errors: 400 `ValidationProblemDetails`, keys = field names, exact messages:
  `name`: "El nombre es obligatorio." / "El nombre no puede superar 200 caracteres." · `description`: "La descripción es obligatoria." · `language`: "Idioma no válido." · `mainMuscleId`: "Elige el músculo principal." · `secondaryMuscleIds`: "Hay músculos secundarios que no existen." · `equipmentId`: "Elige el equipamiento." · `level`: "Nivel no válido." · `photos`: "Máximo 5 fotos por ejercicio." / "La foto {file} supera 20 MB." / "La foto {file} no es JPEG, PNG, WebP ni HEIC." / "La foto {file} no se puede leer." · `gif`: "El GIF supera 10 MB." / "El archivo no es un GIF." / "El GIF no se puede leer."
- Media rules: size checked before decoding; new photos go through `ShrinkPhoto`, appended after the highest existing `SortOrder`; a new GIF (checked with `EnsureReadable`) replaces the old one; `removeMediaIds` only removes this exercise's Photo/Gif rows; photo total after the edit > 5 → error; `ThumbnailUpdater.Refresh` after any media change.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] Writes_without_login_return_401()
[Fact] Create_stores_shrunk_photo_gif_as_is_and_thumbnail()   // Png(3000,2000) + Gif(300,300,2) → 201; photo media is JPEG 1600 wide; gif bytes == uploaded; ThumbnailId not null
[Fact] Create_with_missing_fields_returns_spanish_errors()     // errors["name"] == ["El nombre es obligatorio."], errors contains "mainMuscleId"
[Fact] Create_rejects_a_gif_sent_as_photo()                    // errors["photos"][0] ends with "no es JPEG, PNG, WebP ni HEIC."
[Fact] Create_rejects_corrupt_photo_with_400()                 // JPEG magic + garbage → 400, "no se puede leer"
[Fact] Create_rejects_photo_over_20_MB()                       // 20 MB + 1 byte with JPEG magic → "supera 20 MB"
[Fact] Update_rejects_more_than_5_photos_in_total()            // 4 existing + 2 new → 400; photo count still 4
[Fact] Update_removing_last_photo_rebuilds_thumbnail_from_gif() // ThumbnailId changes and still not null
[Fact] Update_keeps_provenance_of_imported_exercise()           // Source Wger, License "CC-BY-SA 4" → after PUT same License
[Fact] Delete_removes_exercise_and_its_media()                 // 204; GET exercise 404; GET old media id 404
```

- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** `ExerciseFormReader.ReadAsync(HttpRequest request, GymMarketDbContext db, ImageProcessor images, bool isUpdate) → Task<(ExerciseForm? Form, Dictionary<string, string[]> Errors)>` and the three endpoints. `ExerciseForm` carries parsed fields plus processed photo bytes and GIF bytes, so endpoints only apply them.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: add admin create, edit and delete of exercises`.

---

### Task 6: wger import

**Files:**
- Create: `src/GymMarket.Api/Import/HtmlText.cs`, `src/GymMarket.Api/Import/Wger/{WgerModels.cs, WgerClient.cs, WgerImporter.cs}`; Modify: `Program.cs`, `README.md`
- Create: `tests/GymMarket.Api.Tests/{HtmlTextTests.cs, WgerImporterTests.cs, FakeWgerHandler.cs}`, `tests/GymMarket.Api.Tests/Fixtures/{wger-exerciseinfo-1.json, wger-exerciseinfo-2.json, wger-license.json}`

**Interfaces:**
- Consumes: entities (Task 2), `ImageProcessor`, `ThumbnailUpdater` (Task 3).
- Produces `static string HtmlText.ToPlainText(string? html)`.
- Produces models (snake_case JSON, `JsonNamingPolicy.SnakeCaseLower`), matching the live `exerciseinfo` payload:
  `WgerPage<T>(string? Next, IReadOnlyList<T> Results)`, `WgerExercise(int Id, IReadOnlyList<WgerRef> Muscles, IReadOnlyList<WgerRef> MusclesSecondary, IReadOnlyList<WgerRef> Equipment, IReadOnlyList<WgerImage> Images, IReadOnlyList<WgerTranslation> Translations)`, `WgerRef(int Id)`, `WgerTranslation(string Name, string? Description, int Language, int License, string? LicenseAuthor)`, `WgerImage(string Image, bool IsMain, int License, string? LicenseAuthor)`, `WgerLicense(int Id, string ShortName)`.
- Produces `WgerClient(HttpClient http)` (typed client, base `https://wger.de/api/v2/`, user agent `GymMarket-importer`): `IAsyncEnumerable<WgerExercise> GetExercisesAsync(CancellationToken ct)` (`exerciseinfo/?limit=100`, then each absolute `next`), `Task<IReadOnlyDictionary<int, WgerLicense>> GetLicensesAsync(CancellationToken ct)` (`license/?limit=100`), `Task<byte[]> DownloadAsync(string url, CancellationToken ct)`.
- Produces `WgerImporter(GymMarketDbContext db, WgerClient wger, ImageProcessor images, ThumbnailUpdater thumbnails)`: `Task<ImportSummary> ImportAsync(CancellationToken ct)`; `record ImportSummary(int Imported, int AlreadyThere, int NoSpanishOrEnglish, int ImagesSkipped)`.
- Produces CLI: `dotnet run --project src/GymMarket.Api -- import-wger`.

Mapping rules (from the spec, values pinned):
- Translation: language 4, else 2, else skip (`NoSpanishOrEnglish++`). `Language` = "es" / "en". Name from it; `Description = HtmlText.ToPlainText(...)`, null when empty.
- `License` = short name of the translation's license id (e.g. "CC-BY-SA 4"); `LicenseAuthor` = translation's author, empty → null. The copied text is the translation, so its author is the one credited.
- `SourceId` = exercise id; `SourceUrl` = `https://wger.de/en/exercise/{id}/view-base`; `Source = Wger`.
- First primary muscle with a known `WgerId` → main; remaining primary + secondary with known ids → secondary (distinct, main excluded); unknown ids ignored.
- Equipment: first with a known `WgerId`; none → the row with `WgerId == 7` ("Peso corporal").
- Images: `IsMain` first, then API order, at most 5; each downloaded → `ShrinkPhoto`; any download or decode failure skips that image (`ImagesSkipped++`); `License` short name, `LicenseAuthor` empty → null, `SourceUrl` = image URL. Then `ThumbnailUpdater.Refresh`.
- Existing `SourceId` → `AlreadyThere++`, untouched. One `SaveChangesAsync` per exercise, then `ChangeTracker.Clear()` (keeps memory flat; a failure keeps what was saved). A failure reading a page propagates.
- CLI prints `Importados: {Imported} · Ya existían: {AlreadyThere} · Sin texto en español ni inglés: {NoSpanishOrEnglish} · Imágenes omitidas: {ImagesSkipped}`; on a page failure prints `Error al leer wger: {message}. Lo importado se conserva; vuelve a ejecutar para continuar.` and exits with code 1.

HtmlText algorithm: `<li…>` → `"\n- "`; `<br>`, `<br/>`, `</p>`, `</li>`, `</ol>`, `</ul>` → `"\n"`; strip all other tags; `WebUtility.HtmlDecode`; trim each line; drop empty lines; join with `"\n"`.

Fixtures (trimmed to the model's fields): page 1 (`next` → page 2) holds exercise 1001 (es + en translations, muscles [10, 8], secondary [6], equipment [3, 8], license 2, two images: second `is_main`, licenses 1 with empty author) and 1002 (en only, no images); page 2 holds 1003 (de only) and 1004 (en, muscles [99], equipment [], one image whose URL ends in `missing.png`). `FakeWgerHandler` serves the JSON by URL, `TestImages.Png(2000, 1000)` for image URLs, 404 for `missing.png`.

- [ ] **Step 1: Write the failing tests**

```csharp
// HtmlTextTests
[Fact] Converts_paragraphs_and_list_items_to_lines()
// "<p>Ponte de pie.</p><ol>\n<li>Baja.</li>\n<li>Sube &amp; repite.</li>\n</ol>" → "Ponte de pie.\n- Baja.\n- Sube & repite."
// WgerImporterTests (importer built with new WgerClient(new HttpClient(new FakeWgerHandler()) { BaseAddress = new("https://wger.de/api/v2/") }))
[Fact] Imports_every_page_and_reports_summary()            // Imported 3, AlreadyThere 0, NoSpanishOrEnglish 1, ImagesSkipped 1
[Fact] Maps_spanish_text_muscles_equipment_and_license()   // 1001: Language "es", Name == es name, MainMuscleId 10, secondary {8, 6}, EquipmentId 3, License "CC-BY-SA 4", SourceUrl ".../1001/view-base", Description plain text
[Fact] Falls_back_to_english()                              // 1002: Language "en"
[Fact] Ignores_unknown_ids_and_defaults_to_bodyweight()     // 1004: MainMuscleId null, EquipmentId 7, no photos, imported
[Fact] Stores_main_image_first_with_its_license_and_a_thumbnail() // 1001 photo SortOrder 0 is the is_main one (SourceUrl), License "CC-BY-SA 3", LicenseAuthor null, Kind Thumbnail present, photos are JPEG ≤ 1600
[Fact] Second_run_neither_duplicates_nor_overwrites()      // rename 1001 in DB, run again → AlreadyThere 3, Imported 0, renamed name kept
```

- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** the models, client, importer and CLI command.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: README**: how to run the import (about 980 exercises on wger today, about 650 with Spanish text, about 400 images in total).
- [ ] **Step 6: Commit** `feat: import exercises from wger`.

---

### Task 7: Web — search and exercise page

**Files:**
- Create: `src/GymMarket.Web/` via `npm create vite@latest src/GymMarket.Web -- --template react-ts`, then `npm install react-router`
- Modify: `src/GymMarket.Web/vite.config.ts` (proxy `/api` → `http://localhost:5080`)
- Create: `src/GymMarket.Web/src/{api.ts, types.ts, App.tsx, styles.css, pages/SearchPage.tsx, pages/ExercisePage.tsx}`; Modify: `README.md`

**Interfaces:**
- Consumes: Task 2 endpoints and DTOs; `types.ts` mirrors `PagedResult`, `ExerciseListItem`, `ExerciseDetail`, `MediaInfo`, `ProvenanceInfo`, `LookupItem` with the same property names in camelCase.
- Produces `api.ts`: `searchExercises(params: { q?: string; muscleId?: number; equipmentId?: number; page?: number }): Promise<PagedResult<ExerciseListItem>>`, `getExercise(id: number): Promise<ExerciseDetail | null>`, `getMuscles()`, `getEquipment(): Promise<LookupItem[]>`, `mediaUrl(id: number): string` (`/api/media/{id}`).
- Produces routes: `/` search, `/ejercicios/:id` detail (Task 8 adds `/admin/login`, `/admin/ejercicios/nuevo`, `/admin/ejercicios/:id/editar`).

- [ ] **Step 1: Search page**: search state in the URL query (`q`, `muscle`, `equipment`, `page`) so back works; text input debounced 300 ms, placeholder "Buscar ejercicio…"; selects "Músculo" / "Equipamiento" with first option "Todos"; card grid (thumbnail or a grey placeholder, name, main muscle, equipment, badge "EN" when `language === "en"`); pagination "Anterior" / "Siguiente"; empty state "No hay ejercicios"; error state "No se pudo cargar." with a "Reintentar" button.
- [ ] **Step 2: Exercise page**: GIF, photo gallery, description with line breaks preserved (`white-space: pre-line`, never `dangerouslySetInnerHTML`), muscles, equipment, level labels Beginner "Principiante", Intermediate "Intermedio", Advanced "Avanzado"; when `provenance.source === "Wger"` the line "Fuente: wger.de · Autor: {author} · Licencia: {license}" (omit "Autor" when null) linking to `sourceUrl`; each imported photo captioned "Foto: {author} · {license}" (author omitted when null); not found → "Este ejercicio no existe".
- [ ] **Step 3: Verify** `npm run build` in `src/GymMarket.Web` → exits 0. With the API running and the import done, `npm run dev`: search "sentadilla", filter by "Cuádriceps", open a wger exercise and see the attribution line.
- [ ] **Step 4: README**: `npm install` and `npm run dev`.
- [ ] **Step 5: Commit** `feat: add exercise search and detail pages`.

---

### Task 8: Web — admin login and exercise form

**Files:**
- Create: `src/GymMarket.Web/src/{auth.tsx, pages/LoginPage.tsx, pages/ExerciseFormPage.tsx}`
- Modify: `src/GymMarket.Web/src/{api.ts, App.tsx, pages/SearchPage.tsx, pages/ExercisePage.tsx}`

**Interfaces:**
- Consumes: Task 4 and Task 5 endpoints, form field names and error keys.
- Produces `api.ts`: `login(userName, password): Promise<boolean>`, `logout()`, `me(): Promise<string | null>`, `saveExercise(form: FormData, id?: number): Promise<{ ok: true; exercise: ExerciseDetail } | { ok: false; errors: Record<string, string[]> }>`, `deleteExercise(id: number)`; `auth.tsx`: `useAdmin(): { userName: string | null; refresh(): void }`.

- [ ] **Step 1: Login page** (`/admin/login`): "Usuario", "Contraseña", button "Entrar", wrong credentials → "Usuario o contraseña incorrectos."; success → back to `/`. A "Salir" link when logged in.
- [ ] **Step 2: Form page** (new and edit): fields with labels "Nombre", "Descripción", "Idioma" (Español / Inglés, default Español), "Músculo principal", "Músculos secundarios" (multi-select), "Equipamiento", "Nivel" (optional). Photo picker (`accept="image/jpeg,image/png,image/webp,image/heic,.heic"`, multiple) with previews; existing photos and GIF with a "Quitar" toggle → `removeMediaIds`; GIF picker (`accept="image/gif"`). Client checks mirror the server limits (5 photos, 20 MB, 10 MB) before sending; server errors appear under their field. Save → exercise page.
- [ ] **Step 3: Admin actions**: "Nuevo ejercicio" on the search page, "Editar" / "Eliminar" on the exercise page, only when `useAdmin().userName` is set; delete asks `window.confirm("¿Eliminar este ejercicio?")`, then returns to `/`.
- [ ] **Step 4: Verify** `npm run build` → exits 0; by hand: log in, create an exercise with a phone photo and a GIF, edit it (remove a photo), delete it.
- [ ] **Step 5: Commit** `feat: add admin login and exercise form`.

---

## Final verification

- [ ] `dotnet test` all green; `npm run build` exits 0.
- [ ] Fresh database: run `import-wger`; the summary roughly matches the README figures; a second run reports `Importados: 0`.
- [ ] Upload a real iPhone HEIC photo through the form: stored as JPEG, upright, no GPS (`GetExifProfile()` null on the stored bytes).
- [ ] Database size after the import (`sp_spaceused` on `GymMarket`) noted in the README, against the 10 GB LocalDB cap.
