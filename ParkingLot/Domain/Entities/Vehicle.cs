using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities;

public class Vehicle : Entity
{
    public VehicleType Type { get; set; }
    public DateTime ParkedAt { get; set; } = DateTime.UtcNow;
}
