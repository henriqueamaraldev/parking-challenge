namespace Application.Services.Parkings.Dtos;

public class ParkingLotStatusDto
{
    public string Name { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int AvailableSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public List<SpotTypeStatusDto> SpotsByType { get; set; } = new();
    public List<SectionStatusDto> Sections { get; set; } = new();
}

public class SpotTypeStatusDto
{
    public string Type { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Available { get; set; }
}

public class SectionStatusDto
{
    public string Name { get; set; } = string.Empty;
    public List<ParkingSpotDto> Spots { get; set; } = new();
}
