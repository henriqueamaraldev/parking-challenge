using Domain.Enums;

namespace Application.Services.Parkings.Dtos;

public class ParkingSpotDto
{
    public string Code { get; set; } = string.Empty;
    public SpotType Type { get; set; }
    public bool IsOccupied { get; set; }
    public VehicleType? VehicleType { get; set; }
}
