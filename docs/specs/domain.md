# Domain Spec — Parking Lot

## Entities

### ParkingLot
Represents the physical parking structure. Holds a collection of `ParkingSpot`s and a `TotalCapacity` derived from the number of spots at seed time.

### ParkingSpot
A single parkable unit. Key fields:
- `Code` — unique human-readable identifier (e.g. `B15`, `C3`)
- `Section` — letter grouping used for consecutive-spot queries (e.g. `A`, `B`)
- `Position` — integer within the section, used to determine adjacency
- `Type` — `Motorcycle | Regular | Van`
- `IsOccupied` — current availability flag
- `VehicleId` — FK to the vehicle currently occupying the spot (nullable)
- `GroupVehicleId` — shared `Guid` linking all spots occupied by the same van instance (nullable)

### Vehicle
Ephemeral record created on park, holds only `Type`. Deleted implicitly via `SetNull` on `VehicleId` when unparked.

## Enums

| VehicleType | Value |
|---|---|
| Motorcycle | 1 |
| Car | 2 |
| Van | 3 |

| SpotType | Value |
|---|---|
| Motorcycle | 1 |
| Regular | 2 |
| Van | 3 |

## Business Rules

### Spot Acceptance (`ParkingSpot.CanAcceptVehicle`)
| Vehicle | Accepted spot types |
|---|---|
| Motorcycle | Any (Motorcycle, Regular, Van) |
| Car | Regular, Van |
| Van | Van (single spot) or Regular (3 consecutive, handled in service) |

### Van Multi-Spot Logic
When a Van parks in a `Regular` spot, the service queries 3 consecutive spots starting at `spot.Position` within `spot.Section`. All three must exist and be unoccupied. On park, a shared `GroupVehicleId` is assigned to all three spots.

### Unpark
If the spot has a `GroupVehicleId`, all spots sharing that ID are freed atomically. Otherwise only the target spot is freed.
