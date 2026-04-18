# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

All commands run from `ParkingLot/`.

```bash
# Start the database
docker-compose up -d

# Run the API (auto-migrates and seeds on first run in Development)
cd ParkingLot/Api && dotnet run

# Run all tests
dotnet test ParkingLot/Tests/Tests.csproj

# Run a single test by name
dotnet test ParkingLot/Tests/Tests.csproj --filter "FullyQualifiedName~ParkAsync_VanInVanSpot"

# Add a new EF migration
dotnet ef migrations add <MigrationName> --project ParkingLot/Infrastructure --startup-project ParkingLot/Api
```

Swagger is available at `https://localhost:7001/swagger` when running in Development.

## Architecture

Clean Architecture with four layers. Dependency direction: `Api → Application → Domain`; `Infrastructure` is referenced by `Application` (repositories are defined as interfaces in `Infrastructure` and injected via DI in `Api/Program.cs`).

```
Domain/          Pure entities and enums. No dependencies.
Application/     ParkingService, DTOs, ServiceException. References Infrastructure for repository interfaces.
Infrastructure/  EF Core, AppDbContext, Repository<T>, migrations, DbInitializer seeder.
Api/             Controllers, CustomExceptionMiddleware, Program.cs DI wiring.
Tests/           xUnit + NSubstitute. Domain unit tests and ParkingService unit tests with mocked repositories.
```

## Key Patterns

**Generic Repository** — `IRepository<T>` exposes `GetAsync` and `FirstAsync` with an optional `Func<IQueryable<T>, IQueryable<T>>? query` parameter for eager loading. Callers pass `.Include()` chains directly from the service layer:
```csharp
await _spotRepository.GetAsync(s => s.ParkingLotId == lot.Id, q => q.Include(s => s.Vehicle), ct);
```

**Specialized Repository** — `IParkingSpotRepository` extends `IRepository<ParkingSpot>` with three domain-specific queries: `GetByCodeAsync`, `GetConsecutiveSpotsAsync`, and `GetSpotsByGroupVehicleIdAsync`.

**Error handling** — Services throw `ServiceException(message, HttpStatusCode)`. `CustomExceptionMiddleware` catches it and returns a JSON `{ "error": "..." }` with the corresponding status code. Unhandled exceptions return 500.

**DTO mapping** — Done manually inside service methods. No AutoMapper.

## Domain Rules

- `Motorcycle` parks in any spot type.
- `Car` parks in `Regular` or `Van` spots.
- `Van` parks in a single `Van` spot, or in 3 consecutive `Regular` spots within the same section.
- Van multi-spot parking uses a `GroupVehicleId` (shared `Guid`) across all occupied spots so that unparking any one spot frees the whole group.
- Consecutive spots are identified by `Section` (string) + `Position` (int). `GetConsecutiveSpotsAsync` queries `Position >= start && Position < start + count`.

## Concurrency

Van parking into 3 consecutive regular spots opens a `Serializable` PostgreSQL transaction via `BeginTransactionAsync(IsolationLevel.Serializable)`. A concurrent conflict surfaces as a `DbUpdateException` with `SqlState = "40001"` (serialization_failure), which is mapped to a 409 response.

## Database

PostgreSQL 15 via Docker on port **5435** (mapped from 5432). Connection string is in `Api/appsettings.json`. `DbInitializer` seeds one parking lot with 50 spots across 4 sections (A: 10 Motorcycle, B: 20 Regular, C: 10 Van, D: 10 Regular) on first run. `TotalCapacity` is derived from `spots.Count` at seed time.
