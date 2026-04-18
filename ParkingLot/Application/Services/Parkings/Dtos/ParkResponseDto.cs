namespace Application.Services.Parkings.Dtos;

public class ParkResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> AffectedSpotCodes { get; set; } = new();
}
