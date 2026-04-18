# API Spec — Parking Spot Endpoints

Base path: `/api`

All requests are assumed to come from a trusted source — no authentication required.

---

## POST /api/parking-spot/{id}/park

Parks a vehicle in the spot identified by `{id}` (spot `Code`, e.g. `B15`).

**Body**
```json
{ "vehicleType": "Car" }
```
`vehicleType` accepts: `Motorcycle`, `Car`, `Van` (case-insensitive string enum).

**Success — 200**
```json
{
  "success": true,
  "message": "Vehicle parked successfully.",
  "affectedSpotCodes": ["B15"]
}
```
For a van occupying 3 consecutive spots:
```json
{
  "success": true,
  "message": "Vehicle parked successfully.",
  "affectedSpotCodes": ["D1", "D2", "D3"]
}
```

**Error responses**
| Status | Condition |
|---|---|
| 400 | Spot type cannot accept this vehicle type |
| 404 | Spot code not found |
| 409 | Spot already occupied, not enough consecutive spots, or concurrent serialization conflict |

---

## POST /api/parking-spot/{id}/unpark

Frees the spot identified by `{id}`. If the spot belongs to a van group, all associated spots are freed.

**Success — 200**
```json
{
  "success": true,
  "message": "Spot(s) freed successfully.",
  "affectedSpotCodes": ["D1", "D2", "D3"]
}
```

**Error responses**
| Status | Condition |
|---|---|
| 400 | Spot is already free |
| 404 | Spot code not found |

---

## GET /api/parking-lot

Returns current status of the entire parking lot.

**Success — 200**
```json
{
  "name": "Main City Parking",
  "totalCapacity": 50,
  "availableSpots": 47,
  "occupiedSpots": 3,
  "spotsByType": [
    { "type": "Motorcycle", "total": 10, "available": 10 },
    { "type": "Regular", "total": 30, "available": 27 },
    { "type": "Van", "total": 10, "available": 10 }
  ],
  "sections": [
    {
      "name": "B",
      "spots": [
        { "code": "B1", "type": "Regular", "isOccupied": false, "vehicleType": null },
        { "code": "B2", "type": "Regular", "isOccupied": true, "vehicleType": "Car" }
      ]
    }
  ]
}
```

---

## Error envelope

All errors return:
```json
{ "error": "Human-readable message." }
```
