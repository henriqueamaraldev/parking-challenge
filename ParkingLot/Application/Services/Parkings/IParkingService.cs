using Application.Services.Parkings.Dtos;
using Domain.Enums;

namespace Application.Services.Parkings;

public interface IParkingService
{
    Task<ParkResponseDto> ParkAsync(string spotCode, VehicleType vehicleType, CancellationToken cancellationToken = default);
    Task<ParkResponseDto> UnparkAsync(string spotCode, CancellationToken cancellationToken = default);
    Task<ParkingLotStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
}
