using Application.Services.Parkings;
using Application.Services.Parkings.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/parking-spot")]
public class ParkingSpotController : ControllerBase
{
    private readonly IParkingService _parkingService;

    public ParkingSpotController(IParkingService parkingService)
    {
        _parkingService = parkingService;
    }

    [HttpPost("{id}/park")]
    public async Task<IActionResult> Park(string id, [FromBody] ParkRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _parkingService.ParkAsync(id, request.VehicleType, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id}/unpark")]
    public async Task<IActionResult> Unpark(string id, CancellationToken cancellationToken)
    {
        var result = await _parkingService.UnparkAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/parking-lot")]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var result = await _parkingService.GetStatusAsync(cancellationToken);
        return Ok(result);
    }
}
