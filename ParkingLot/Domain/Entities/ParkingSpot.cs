using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities;

public class ParkingSpot : Entity
{
    public string Code { get; set; } = string.Empty;
    public SpotType Type { get; set; }
    public string Section { get; set; } = string.Empty;
    public int Position { get; set; }
    public bool IsOccupied { get; set; }

    public Guid ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }

    public Guid? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    // For multi-spot vehicles (vans), this links all spots occupied by the same vehicle instance
    public Guid? GroupVehicleId { get; set; }

    public bool CanAcceptVehicle(VehicleType vehicleType)
    {
        return vehicleType switch
        {
            VehicleType.Motorcycle => true, // Motorcycle can park anywhere
            VehicleType.Car => Type == SpotType.Regular || Type == SpotType.Van,
            VehicleType.Van => Type == SpotType.Van || Type == SpotType.Regular, // Van can park in Van spot or 3 Regular spots (handled in service)
            _ => false
        };
    }

    public void Park(Vehicle vehicle, Guid? groupVehicleId = null)
    {
        if (IsOccupied)
            throw new InvalidOperationException($"Spot {Code} is already occupied.");

        IsOccupied = true;
        VehicleId = vehicle.Id;
        Vehicle = vehicle;
        GroupVehicleId = groupVehicleId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Unpark()
    {
        IsOccupied = false;
        VehicleId = null;
        Vehicle = null;
        GroupVehicleId = null;
        UpdatedAt = DateTime.UtcNow;
    }
}
