# Gym Market

Exercise knowledge base for gyms (v1, runs locally).

## How it works

![Architecture of Gym Market: a request goes from the browser through the Api, Application and Infrastructure projects to the database](docs/architecture/gym-market.svg)

Interactive version: [docs/architecture/gym-market.html](docs/architecture/gym-market.html) (download the file and open it in a browser).

The layers:

- `GymMarket.Web`: React 19 single-page app. In development, Vite serves it on port 5173 and proxies `/api` to the API.
- `GymMarket.Api` (port 5080): minimal API endpoints that only turn HTTP into a MediatR request and map the returned `Result` to an HTTP response. It also has the admin cookie login and the `hash-password` and `import-wger` commands.
- `GymMarket.Application`: one MediatR handler per use case. It declares the interfaces (ports) it needs, such as `IExerciseRepository`.
- `GymMarket.Domain`: the entities and enums. It depends on nothing.
- `GymMarket.Infrastructure`: implements the ports with EF Core on SQL Server LocalDB, Magick.NET for images and an HTTPS client for wger.de.

Project references: Api uses Application and Infrastructure, Infrastructure uses Application, Application uses Domain.

One request, for example a search:

![A search request goes from the search page through the Vite dev server, the Api endpoint, ValidationBehavior, the handler and the repository to the database, and the answer comes back the same way](docs/architecture/request-flow.svg)

Interactive version: [docs/architecture/request-flow.html](docs/architecture/request-flow.html) (download the file and open it in a browser). Each participant links to the code it was drawn from.

1. The search page calls `/api/exercises` on the Vite dev server, which forwards it to the API on port 5080.
2. The endpoint sends a MediatR request. `ValidationBehavior` first runs the FluentValidation validators of that request. A search has none, so the handler runs. When a rule fails (creating or editing an exercise), it returns `Result.Invalid`: the handler never runs and the answer is HTTP 400 with the errors by field.
3. The handler calls a repository interface. Infrastructure runs the query with EF Core against LocalDB: the total count, then one page of 20 exercises.
4. The handler returns a `Result` and the endpoint maps it to the HTTP response: 200, 404 or 400.

## Prerequisites

- .NET 10 SDK (pinned in `global.json`)
- Node.js 22.22 or later
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

## Admin account

Create the password hash, then store the admin credentials in user-secrets (never in the repo):

```
dotnet run --project src/GymMarket.Api -- hash-password "<your password>"
dotnet user-secrets set Admin:UserName "<user>" --project src/GymMarket.Api
dotnet user-secrets set Admin:PasswordHash "<hash printed above>" --project src/GymMarket.Api
```

## Run the API

```
dotnet run --project src/GymMarket.Api
```

The API listens on http://localhost:5080 and creates or updates the `GymMarket` database on startup.

## Import exercises from wger

```
dotnet run --project src/GymMarket.Api -- import-wger
```

Imports the open exercise catalog of [wger](https://wger.de) (about 980 exercises, about 650 with Spanish text, about 400 images in total), keeping each exercise's author and license. Running it again only adds exercises not imported yet; edits made by the admin are kept.

The first run takes about 3 minutes. Afterwards the database takes about 144 MB on disk (about 42 MB of data, of which 25 MB are the 397 photos), far below the 10 GB limit of LocalDB.

## Run the website

With the API running:

```
cd src/GymMarket.Web
npm install
npm run dev
```

Open http://localhost:5173. Vite sends `/api` calls to the API on port 5080.

The admin signs in at http://localhost:5173/admin/login to create, edit and delete exercises.

## Tests

```
dotnet test
```

Tests use a separate `GymMarket_Tests` database on LocalDB.
