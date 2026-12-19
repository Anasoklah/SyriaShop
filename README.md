# SyriaShop

A professional **e-commerce REST API** built in **.NET 10** with Clean Architecture.
Scoped like a real shop (catalog → cart → orders), not a marketplace.
Developed AI-first: the human drives, the AI implements — rules in [`AGENTS.md`](AGENTS.md).

| Tech | Choice |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| Database | SQL Server (EF Core) |
| Auth | JWT + roles (Admin, Customer) |
| Payments | Cash on delivery |
| Localization | Arabic + English |
| Tests | xUnit (unit + integration) |

## Project structure

```
src/
  SyriaShop.Domain          Entities, domain logic — no framework dependencies
  SyriaShop.Application     Use cases, interfaces, DTOs
  SyriaShop.Infrastructure  EF Core, Migrations, repository implementations
  SyriaShop.Api             Controllers, dependency injection wiring
tests/
  SyriaShop.UnitTests
  SyriaShop.IntegrationTests
```

## Run locally

```bash
dotnet build SyriaShop.slnx
dotnet test SyriaShop.slnx
dotnet run --project src/SyriaShop.Api
```

## React client (first slice)

A small React + Vite client lives in `client/`. It uses the real API; there is no mock data.

```bash
cd client
cp .env.example .env
npm install
npm run dev
```

Set `VITE_API_BASE_URL` in `client/.env` (project root of the client, not `client/src/`) to the running API's base URL; `http://localhost:5019` matches the Development launch profile. Restart `npm run dev` after changing `.env`. Run the API with `dotnet run --project src/SyriaShop.Api` in the Development environment; the API allows browser requests only from `http://localhost:5173` in Development.

`npm run build` produces `client/dist/`. `node_modules/` is gitignored; `package-lock.json` is committed.

## Documentation

- [`PLAN.md`](PLAN.md) — roadmap and honest status of every phase
- [`AGENTS.md`](AGENTS.md) — the rules any AI assistant must follow in this repo

## Status

Work in progress — see [`PLAN.md`](PLAN.md) for the live checklist.
