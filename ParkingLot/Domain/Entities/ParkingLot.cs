using Domain.Entities.Base;

namespace Domain.Entities;

public class ParkingLot : Entity
{
    public string Name { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public ICollection<ParkingSpot> Spots { get; set; } = new List<ParkingSpot>();
}
