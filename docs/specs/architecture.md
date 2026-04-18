# Architecture Spec

## Layer Responsibilities

| Layer | Project | Responsibility |
|---|---|---|
| Api | `Api` | HTTP concerns only — routing, request/response binding, middleware |
| Application | `Application` | Use cases (`ParkingService`), DTOs, `ServiceException` |
| Domain | `Domain` | Entities, enums, business rules (`CanAcceptVehicle`, `Park`, `Unpark`) |
| Infrastructure | `Infrastructure` | EF Core, `AppDbContext`, `Repository<T>`, migrations, seeder |
| Tests | `Tests` | xUnit + NSubstitute unit tests |

Dependency direction: `Api → Application → Domain`. `Infrastructure` is referenced by `Application` for repository interfaces and by `Api` for DI registration. `Domain` has no external dependencies.

## Repository Pattern

`IRepository<T>` is the generic base:
- `GetAsync(predicate, query?, ct)` — filtered list, optional `Func<IQueryable<T>, IQueryable<T>>` for includes
- `FirstAsync(predicate, query?, ct)` — single entity with optional includes
- `BeginTransactionAsync(IsolationLevel, ct)` — opens a DB transaction, used for van concurrency

`IParkingSpotRepository` extends it with three domain-specific methods:
- `GetByCodeAsync` — lookup by `Code` with `Vehicle` eagerly loaded
- `GetConsecutiveSpotsAsync` — range query by `Section` + `Position` for van parking
- `GetSpotsByGroupVehicleIdAsync` — fetch all spots sharing a `GroupVehicleId` for unpark

## Concurrency Strategy

Van parking in 3 consecutive regular spots is the only write path with a race condition. It is protected with a PostgreSQL `Serializable` transaction. A `40001` serialization failure is caught at the service layer and returned as 409 Conflict, signalling the client to retry.

## Exception Flow

```
ServiceException thrown in ParkingService
    → bubbles to CustomExceptionMiddleware
    → HTTP status from ServiceException.StatusCode
    → { "error": "message" }

Unhandled exception
    → CustomExceptionMiddleware logs + returns 500
    → { "error": "raw message" }  ← consider masking in production
```

## Seeded Data

| Section | Type | Count |
|---|---|---|
| A | Motorcycle | 10 |
| B | Regular | 20 |
| C | Van | 10 |
| D | Regular | 10 |

`TotalCapacity` is set to `spots.Count` at seed time (currently 50). Adding sections requires no code change — just update `DbInitializer`.
