# Parking Lot Challenge

This is a technical solution for the Parking Lot management challenge, built with **.NET 10** following **Clean Architecture** principles and mirroring the architectural patterns of the AVA project.

## Architecture

The solution is divided into 5 projects:
- **Api**: Presentation layer with REST controllers and middlewares.
- **Application**: Use cases, services, DTOs, and custom exceptions.
- **Domain**: Pure business logic, entities, and enums.
- **Infrastructure**: Data access, EF Core mappings, and repositories.
- **Tests**: Unit tests for domain and application logic.

## Key Features

- **Real-time Capacity Monitoring**: `GET /api/parking-lot` returns detailed status of the lot, sections, and spot types.
- **Spot Type Status**: Tracks Motorcycle, Regular, and Van spots.
- **Multi-Spot Vehicle Management**: Vans can park in dedicated Van spots or occupy 3 consecutive Regular spots.
- **Atomic Operations**: Parking a van in multiple spots is handled as a single atomic transaction.
- **Clean Architecture**: Proper separation of concerns and dependency injection.

## Business Rules

- **Motorcycles** can park in any available spot.
- **Cars** can park in Regular or Van spots.
- **Vans** can park in Van spots or 3 consecutive Regular spots.
- **Unparking** a van frees all associated spots automatically.

## Tech Stack

- **Framework**: .NET 10
- **Database**: PostgreSQL 15 (via Docker)
- **ORM**: Entity Framework Core
- **Documentation**: Swagger/OpenAPI
- **Testing**: xUnit

## Getting Started

### Prerequisites

- Docker Desktop
- .NET 10 SDK

### Setup

1. **Database**: Start the PostgreSQL container:
   ```bash
   docker-compose up -d
   ```

2. **Run the API**:
   ```bash
   cd Api
   dotnet run
   ```
   The API will be available at `https://localhost:7001` (or the port shown in the terminal). Swagger UI is available at `/swagger`.

3. **Database Initialization**: The system automatically applies migrations and seeds initial data (Parking Lot, Sections, and Spots) on startup in Development mode.

## API Endpoints

- `POST /api/parking-spot/{id}/park`: Park a vehicle. Body: `{ "vehicleType": "Van" }`
- `POST /api/parking-spot/{id}/unpark`: Free a spot (and associated spots for vans).
- `GET /api/parking-lot`: Get current parking lot status.

## Technical Decisions & Trade-offs

- **No Authentication**: As per requirements ("assume trusted source"), authentication was omitted to focus on core logic.
- **Consecutiveness Logic**: Spots have `Section` and `Position` fields. The service queries for consecutive positions within the same section to accommodate vans.
- **Repository Pattern**: Used to abstract data access, following the AVA project pattern.
- **Custom Middleware**: Handles exceptions globally and returns consistent JSON responses.
- **Manual Mapping**: DTO mapping is done manually in services to keep the solution simple and avoid dependencies like AutoMapper for this scope.
