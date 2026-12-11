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

## Tests

```
dotnet test
```

Tests use a separate `GymMarket_Tests` database on LocalDB.
