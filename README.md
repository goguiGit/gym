# Gym Market

Exercise knowledge base for gyms (v1, runs locally).

## Prerequisites

- .NET 10 SDK (pinned in `global.json`)
- Node.js 20 or later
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
