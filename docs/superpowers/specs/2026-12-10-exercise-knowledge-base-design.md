# Gym Market — v1: Exercise knowledge base

## Intent

Gym Market ("market" is only the product name). The end product: specialized trainers build
workout routines for their students from a shared exercise knowledge base, and each student
receives their routine as a PDF or an interactive video.

The knowledge base is the core and the most important part. v1 builds only it, running
locally, filled from an open-source catalog (wger) and completed by hand. Trainers, routines
and students come in later phases and must not be blocked by v1 choices.

Scope is gym exercises: those you can do in a gym. The product could later cover other
disciplines; v1 does not prepare for them beyond not blocking them.

## Goals (v1)

- Fill the base on day one by importing the wger open exercise catalog.
- An administrator creates, edits and deletes exercises, with photos and a GIF, from a web UI.
- Anyone (no login) searches and views exercises.
- Everything about an exercise, **photos and GIFs included, is stored in the database**
  (explicit user requirement), imported images too.
- Imported content keeps its source, author and license, shown on the exercise page.
- Runs locally on the developer machine.

## Non-goals (v1)

- Trainer profiles, students, routines, PDF or video generation (later phases).
- Disciplines other than gym.
- Other catalogs: free-exercise-db (image license unconfirmed) and the ExerciseDB-style GIF
  sets (GIFs owned by a third party or sold).
- wger videos, and keeping imported exercises in sync with later changes on wger.
- Deployment, hosting, CI.
- User registration or more than one admin account.
- Admin UI to manage the muscle and equipment lists.

## Anti-goals

- Images stored on disk, in blob storage or as external URLs: breaks the requirement.
- Listing or searching exercises loads image bytes: the list must stay fast as GIFs pile up.
- Exercises identified by name only: later routines must reference a stable id.
- Imported content shown without its author and license: breaks the wger license.
- A re-import that overwrites what the admin edited by hand.

## Constraints

- Windows machine with .NET 10 SDK, Node 26 and SQL Server LocalDB (`MSSQLLocalDB`).
  No Docker, no PostgreSQL.
- Repository: `github.com/goguiGit/gym`, empty (no commits yet).
- Conventions: conventional commits straight to `main` (no branches, no PRs, no `AB#`);
  backend tests with xUnit + Shouldly; CRLF line endings.
- UI language: Spanish.
- wger exercise data is Creative Commons, license given per entry (mostly CC-BY-SA): each
  exercise and image must show its author and license; adaptations keep the same license.

## Approaches

| | Approach | Trade-off |
|---|---|---|
| **A (picked)** | ASP.NET Core 10 Web API + EF Core + SQL Server LocalDB, React (Vite + TypeScript) frontend | Two apps to run; nothing new to install, the user's daily stack, React suits the later routine builder and interactive student view, .NET can render the routine PDF later. |
| B | ASP.NET Core 10 Razor Pages + LocalDB | One app, fastest v1; the later drag-and-drop routine builder and interactive video are awkward server-rendered. |
| C | Next.js (TypeScript) + SQLite | One app, one language; not the user's stack, and SQLite must be swapped when leaving local. |

The user picked **A**.

Content source, considered separately: wger (per-entry CC license and author, Spanish
translations, photos only), free-exercise-db (~800 exercises, 2 photos each, English, image
license unconfirmed), ExerciseDB-style sets (GIFs not free to reuse). The user picked **wger,
imported automatically, plus manual upload** for what is missing (GIFs included).

## Decided with the user

- "Market" is only the name; v1 is the exercise knowledge base, gym exercises only.
- Content: automatic import from wger, plus manual upload by the admin.
- Only admins upload and edit; searching and viewing are open to anyone.
- v1 runs locally.
- Stack: approach A.
- Exercise fields: name, step-by-step description, main muscle, secondary muscles, equipment,
  level, photos, GIF.
- Search by name text plus filters by muscle and equipment; results as cards with a thumbnail.
- Exercise page shows the GIF, the photos and the steps.
- Photos are shrunk on upload so phone photos work; GIFs are stored as uploaded.
- Git: commit straight to `main`.

## Design (calls made by the designer, open to correction)

### Data model (SQL Server, EF Core)

- **Exercise**
  - `Id` (int identity), `Name` (required, ≤ 200), `Description` (steps, nvarchar(max)),
    `MainMuscleId` (FK, nullable: some wger entries list no muscle), `EquipmentId` (FK,
    required), `Level` (Beginner / Intermediate / Advanced, nullable: wger has no level),
    `CreatedAt`, `UpdatedAt`.
  - `Language` (`es` / `en`): language of name and description, so untranslated imports
    can be found.
  - Provenance: `Source` (Manual / Wger), `SourceId` (wger exercise id, nullable),
    `SourceUrl`, `License`, `LicenseAuthor` (nullable for manual exercises).
    Unique index on (`Source`, `SourceId`) where `SourceId` is not null.
  - `Name` uses an accent- and case-insensitive collation (`Latin1_General_CI_AI`) so
    "elevacion" finds "Elevación". Names are not unique: the catalog has look-alikes.
- **ExerciseSecondaryMuscle**: (`ExerciseId`, `MuscleId`), composite key. The main muscle is
  not repeated here.
- **Muscle**, **Equipment**: `Id`, `Name` (Spanish, unique), `WgerId` (nullable, unique) to
  map imported entries. Seeded by migration from wger's own muscle and equipment lists,
  translated to Spanish, plus "Peso corporal" for exercises with no equipment.
- **ExerciseMedia**: `Id`, `ExerciseId` (FK, cascade delete), `Kind` (Photo / Gif / Thumbnail),
  `ContentType`, `Content` (varbinary(max)), `SizeBytes`, `SortOrder`, and for imported
  images `SourceUrl`, `License`, `LicenseAuthor`.
  A separate table so exercise queries never pull image bytes.
  One exercise has 0..5 photos, 0..1 GIF and 0..1 thumbnail.
- One equipment per exercise in v1 (shortcut: move to many-to-many if exercises with two
  pieces of equipment, e.g. barbell + bench, need filtering by both).

### wger import

- A console command of the API project, run by hand:
  `dotnet run --project src/GymMarket.Api -- import-wger`. One-shot, local, no job queue.
- Reads wger's public REST API (`https://wger.de/api/v2/`), the exercise-info endpoint that
  returns per exercise its translations, muscles, equipment, images and license fields. The
  builder confirms the exact endpoint and paging against the live API.
- All wger categories are imported (they are all doable in a gym).
- Mapping:
  - Name and description: the Spanish translation when there is one, else English
    (`Language` records which). An exercise with neither is skipped.
  - Description arrives as HTML: converted to plain text with line breaks. Imported HTML is
    never rendered as HTML (XSS).
  - First primary muscle becomes the main muscle; the other primary and the secondary muscles
    become secondary muscles. Muscles and equipment map through `WgerId`.
  - Several pieces of equipment: the first one. None: "Peso corporal".
  - Exercise license, author and link to its wger page are stored on the exercise.
- Images: each one is downloaded once, goes through the same photo pipeline as manual
  uploads (shrink, strip metadata, JPEG), and keeps its own license and author. The main
  image comes first; the thumbnail is generated as for manual uploads. At most 5 photos.
- Re-running adds only exercises not imported yet (by `SourceId`) and never touches existing
  ones, so the admin's edits survive.
- Each exercise is saved in its own transaction: a network failure stops the run with a clear
  message and keeps what was already imported; running again continues.
- Sequential requests with a generic user agent (no personal data), to be polite to wger.
- Prints a summary: imported, skipped (already there), skipped (no es/en text), failed.

### API

- `GET /api/exercises?q=&muscleId=&equipmentId=&page=` — paged (20 per page), name contains
  `q`, `muscleId` matches main **or** secondary muscle. Returns id, name, main muscle,
  equipment, level, language and the thumbnail's media id (null when there is no image).
- `GET /api/exercises/{id}` — full exercise with media ids and provenance, without bytes.
- `GET /api/media/{id}` — streams the bytes with their content type, `ETag` and long-lived
  cache headers (media is immutable: an edit replaces it with a new id).
- `GET /api/muscles`, `GET /api/equipment` — the filter lists.
- Admin only: `POST /api/exercises`, `PUT /api/exercises/{id}`, `DELETE /api/exercises/{id}`
  (multipart: fields + files), `POST /api/auth/login`, `POST /api/auth/logout`.
- Delete is a hard delete in v1, since nothing references exercises yet. When routines arrive,
  switch to archiving so routines keep their exercises. A deleted imported exercise comes back
  on the next import (shortcut: keep a "do not re-import" list if that becomes a nuisance).
- Editing an imported exercise keeps its provenance: the result is an adaptation that still
  credits the author under the same license.

### Upload validation (trust boundary)

- Photos: JPEG, PNG, WebP or HEIC (iPhone), ≤ 20 MB each as uploaded, at most 5.
  Each is shrunk before saving: EXIF orientation applied, metadata stripped (phone photos carry
  GPS location), longest side ≤ 1600 px, re-encoded as JPEG. Only the shrunk version is stored.
- GIF: ≤ 10 MB, at most 1, stored as uploaded.
- File type checked by magic bytes, not by extension or the client's content type.
- Request size limit set to cover the maximum (5 × 20 MB + 10 MB + fields).
- Image library: Magick.NET (Apache 2.0), because it decodes HEIC on Windows; it also makes the
  thumbnails.
- Field validation in the manual form: name, description, main muscle and equipment required;
  muscle and equipment ids must exist.

### Admin authentication

- One admin account; username and password hash in .NET user-secrets (never in the repo).
- Cookie authentication; a login page in the web UI. Only write endpoints require it.

### Web UI (React, Spanish)

- **Search page** (home): search box, muscle filter, equipment filter, card grid with
  thumbnail, name, muscle, equipment and an "EN" badge on untranslated exercises; pagination;
  empty state ("No hay ejercicios") and an error state when the API fails.
- **Exercise page**: GIF, photo gallery, steps, muscles, equipment, level. For imported
  content an attribution line, e.g. "Fuente: wger.de · Autor: … · Licencia: CC-BY-SA 4.0",
  linking to the wger page, and each imported image's author and license in its caption.
- **Admin**: login page; create / edit form (fields + photo and GIF upload with preview,
  remove existing media); delete with confirmation. Edit and delete buttons visible only to a
  logged-in admin.
- Search cards load a small thumbnail generated at upload or import (from the first photo, or
  the GIF's first frame when there is no photo) and stored as its own `ExerciseMedia` row
  (`Kind` = Thumbnail). Without it, one page of 20 cards can weigh ~100 MB.

### Known limits

- wger has no GIFs: imported exercises come with photos only (some with none). GIFs are added
  by hand.
- How many wger exercises have a Spanish translation is unknown until the first import; the
  rest arrive in English with the "EN" badge, to translate by hand.
- LocalDB, like SQL Server Express, caps a database at 10 GB, and media stored in the database
  counts toward it. With photos shrunk, GIFs dominate: ~1,000 exercises with a 3 MB GIF each
  use about 3 GB.
- CC-BY-SA is satisfied locally by the attribution above; publishing the base later means
  wger-derived content stays under the same license.

### Repository layout and running locally

- `src/GymMarket.Api` (ASP.NET Core), `src/GymMarket.Web` (Vite + React + TS),
  `tests/GymMarket.Api.Tests`; solution `GymMarket.slnx`.
- Connection string to `(localdb)\MSSQLLocalDB`, database `GymMarket`; EF Core migrations
  applied at startup in Development.
- Vite dev server proxies `/api` to the API.

### Testing

- API integration tests (WebApplicationFactory) against a LocalDB test database: search with
  filters, create with media, upload validation rejections, write endpoints refused without
  login, media endpoint returns bytes and content type.
- Import tests against a canned wger response (no network): muscle and equipment mapping,
  Spanish-then-English fallback, HTML turned into plain text, license fields saved, a second
  run neither duplicates nor overwrites.
- Frontend: no test suite in v1 beyond type-checking (shortcut: add component tests when the
  routine builder arrives).

## Left to the builder

- Styling and component library, exact layout and ports.
- Internal structure of the API project, migration names, Spanish names for the seeded
  muscle and equipment lists.
- Exact wger endpoint, paging and field names, confirmed against the live API.

## Later phases (context only)

1. Trainer profile: trainers log in and build routines from exercises (order, sets, reps,
   rest, notes) for their students.
2. Student delivery: the routine as a PDF (QuestPDF is a candidate) or an interactive
   step-by-step video or slideshow built from the exercise GIFs.
3. Other disciplines: add a discipline to exercises and per-discipline muscle and equipment
   lists; every existing exercise becomes "Gimnasio".

v1 must keep stable exercise ids and a reusable media endpoint so these phases can build on it.
