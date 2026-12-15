# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Gym Market is an exercise knowledge base for gyms. Anyone searches and views exercises; one admin creates, edits and deletes them, with photos and a GIF stored in the database. The catalog starts from an import of the open [wger](https://wger.de) catalog. v1 runs locally only: no CI, no deployment, no Docker.

- Backend: .NET 10 minimal API on SQL Server LocalDB, split into `GymMarket.Api`, `GymMarket.Application`, `GymMarket.Infrastructure` and `GymMarket.Domain` under `src/` (solution `GymMarket.slnx`), tested by `tests/GymMarket.Api.Tests`.
- Web: `src/GymMarket.Web` (React 19, Vite, react-router, oxlint).

## Build & Run

Prerequisites: .NET 10 SDK (pinned in `global.json`), Node.js 22.22 or later, SQL Server LocalDB (`(localdb)\MSSQLLocalDB`).

```
dotnet build GymMarket.slnx
dotnet run --project src/GymMarket.Api                  # API on http://localhost:5080
dotnet run --project src/GymMarket.Api -- import-wger   # import the wger catalog
dotnet test                                             # all tests
cd src/GymMarket.Web
npm install
npm run dev                                             # website on http://localhost:5173, needs the API running
npm run build                                           # type check and bundle
npm run lint                                            # oxlint
```

Admin account, kept in user-secrets and never in the repo (the admin signs in at http://localhost:5173/admin/login):

```
dotnet run --project src/GymMarket.Api -- hash-password "<your password>"
dotnet user-secrets set Admin:UserName "<user>" --project src/GymMarket.Api
dotnet user-secrets set Admin:PasswordHash "<hash printed above>" --project src/GymMarket.Api
```

- The API creates or updates the `GymMarket` database when it starts in Development.
- `import-wger` takes about 3 minutes the first time (about 980 exercises and 400 photos). The database then takes about 144 MB, far below the 10 GB limit of LocalDB. Running it again only adds exercises not imported yet.
- `/dev-up` and `/dev-down` (`scripts/dev-up.ps1`, `scripts/dev-down.ps1`) start and stop the API (:5080) and the web (:5173) for manual testing. `/dev-down` stops whatever listens on those two ports and every `GymMarket.Api` process, not only what `/dev-up` started. A running API locks its build output: stop it before `dotnet build` or `dotnet test`.
- New EF migration: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/GymMarket.Infrastructure --startup-project src/GymMarket.Api`.

## Testing

How to run one class or one test, the test database and the test helpers:
`.claude/rules/testing.md` (auto-loaded when working on test files).

## Architecture

Clean Architecture with CQRS: `Api` → `Application` → `Domain`; `Infrastructure` implements the interfaces that `Application` declares.
Layers, request flow and the constraints that are easy to break: `.claude/rules/architecture.md` (auto-loaded when working on `src/`).
Use case naming: `.claude/rules/cqrs-naming.md` (auto-loaded when working on a `UseCases/` folder).
Overview for people, with diagrams made with archify (the layers and one request step by step): `README.md` ("How it works") and `docs/architecture/`. Update them when a layer or the request flow changes.

## Package Rules

- MediatR stays on 12.x: version 13 moved to a commercial license. Never upgrade it.
- Target framework, `Nullable` and `ImplicitUsings` are set once in `Directory.Build.props`. Do not repeat them in a project file.
- Package versions live in each `.csproj`. `GymMarket.Domain` has no package references.
- The EF Core packages and the `dotnet-ef` tool in `dotnet-tools.json` share one version: change them together.
- `Magick.NET-Q8-AnyCPU` is the only image library.
- Web: npm only (`package-lock.json` is committed).

## Project-Specific Conventions

- Text a user reads is Spanish: validation messages, the console output of `import-wger`, the web UI and its routes, the seeded muscle and equipment names. Code, comments, docs and commit messages are English (the two files in `.claude/commands/` are Spanish).
- Line endings are CRLF (`.gitattributes`).
- Conventional commits: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`.

## Docs

Design specs and implementation plans are in `docs/superpowers/`. What goes where and the file naming: `.claude/rules/specs.md` (auto-loaded when working on `docs/`).
