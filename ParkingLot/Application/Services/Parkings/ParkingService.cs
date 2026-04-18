using Application.Exceptions;
using Application.Services.Parkings.Dtos;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Net;

namespace Application.Services.Parkings;

public class ParkingService : IParkingService
{
    private readonly IParkingSpotRepository _spotRepository;
    private readonly IRepository<ParkingLot> _lotRepository;
    private readonly IRepository<Vehicle> _vehicleRepository;

    public ParkingService(
        IParkingSpotRepository spotRepository,
        IRepository<ParkingLot> lotRepository,
        IRepository<Vehicle> vehicleRepository)
    {
        _spotRepository = spotRepository;
        _lotRepository = lotRepository;
        _vehicleRepository = vehicleRepository;
    }

    public async Task<ParkResponseDto> ParkAsync(string spotCode, VehicleType vehicleType, CancellationToken cancellationToken = default)
    {
        var spot = await _spotRepository.GetByCodeAsync(spotCode, cancellationToken);
        if (spot == null)
            throw new ServiceException("Spot not found.", HttpStatusCode.NotFound);

        if (spot.IsOccupied)
            throw new ServiceException("Spot is already occupied.", HttpStatusCode.Conflict);

        if (!spot.CanAcceptVehicle(vehicleType))
            throw new ServiceException($"Spot {spotCode} cannot accept a {vehicleType}.", HttpStatusCode.BadRequest);

        var occupiedSpots = new List<ParkingSpot>();

        if (vehicleType == VehicleType.Van && spot.Type == SpotType.Regular)
        {
            await using var tx = await _spotRepository.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var consecutiveSpots = (await _spotRepository.GetConsecutiveSpotsAsync(spot.Section, spot.Position, 3, cancellationToken)).ToList();

                if (consecutiveSpots.Count < 3)
                    throw new ServiceException("Not enough consecutive spots for a van.", HttpStatusCode.Conflict);

                if (!AreConsecutive(consecutiveSpots))
                    throw new ServiceException("Spots are not consecutive.", HttpStatusCode.Conflict);

                if (consecutiveSpots.Any(s => s.IsOccupied))
                    throw new ServiceException("One or more consecutive spots are already occupied.", HttpStatusCode.Conflict);

                var vehicle = new Vehicle { Type = vehicleType };
                await _vehicleRepository.AddAsync(vehicle, cancellationToken);

                var groupVehicleId = Guid.NewGuid();
                foreach (var s in consecutiveSpots)
                {
                    s.Park(vehicle, groupVehicleId);
                    _spotRepository.Update(s);
                    occupiedSpots.Add(s);
                }

                await _spotRepository.CommitAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsSerializationFailure(ex))
            {
                await tx.RollbackAsync(cancellationToken);
                throw new ServiceException("Parking spots were taken by a concurrent request. Please try again.", HttpStatusCode.Conflict);
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        }
        else
        {
            var vehicle = new Vehicle { Type = vehicleType };
            await _vehicleRepository.AddAsync(vehicle, cancellationToken);
            spot.Park(vehicle);
            _spotRepository.Update(spot);
            occupiedSpots.Add(spot);
            await _spotRepository.CommitAsync(cancellationToken);
        }

        return new ParkResponseDto
        {
            Success = true,
            Message = "Vehicle parked successfully.",
            AffectedSpotCodes = occupiedSpots.Select(s => s.Code).ToList()
        };
    }

    public async Task<ParkResponseDto> UnparkAsync(string spotCode, CancellationToken cancellationToken = default)
    {
        var spot = await _spotRepository.GetByCodeAsync(spotCode, cancellationToken);
        if (spot == null)
            throw new ServiceException("Spot not found.", HttpStatusCode.NotFound);

        if (!spot.IsOccupied)
            throw new ServiceException("Spot is already free.", HttpStatusCode.BadRequest);

        var freedSpotCodes = new List<string>();

        if (spot.GroupVehicleId.HasValue)
        {
            var groupSpots = await _spotRepository.GetSpotsByGroupVehicleIdAsync(spot.GroupVehicleId.Value, cancellationToken);
            foreach (var s in groupSpots)
            {
                s.Unpark();
                _spotRepository.Update(s);
                freedSpotCodes.Add(s.Code);
            }
        }
        else
        {
            spot.Unpark();
            _spotRepository.Update(spot);
            freedSpotCodes.Add(spot.Code);
        }

        await _spotRepository.CommitAsync(cancellationToken);

        return new ParkResponseDto
        {
            Success = true,
            Message = "Spot(s) freed successfully.",
            AffectedSpotCodes = freedSpotCodes
        };
    }

    public async Task<ParkingLotStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var lot = await _lotRepository.FirstAsync(p => true, cancellationToken: cancellationToken);
        if (lot == null)
            throw new ServiceException("Parking lot not found.", HttpStatusCode.NotFound);

        var spots = (await _spotRepository.GetAsync(s => s.ParkingLotId == lot.Id, q => q.AsNoTracking().Include(s => s.Vehicle), cancellationToken)).ToList();

        var status = new ParkingLotStatusDto
        {
            Name = lot.Name,
            TotalCapacity = lot.TotalCapacity,
            AvailableSpots = spots.Count(s => !s.IsOccupied),
            OccupiedSpots = spots.Count(s => s.IsOccupied),
            SpotsByType = spots.GroupBy(s => s.Type)
                .Select(g => new SpotTypeStatusDto
                {
                    Type = g.Key.ToString(),
                    Total = g.Count(),
                    Available = g.Count(s => !s.IsOccupied)
                }).ToList(),
            Sections = spots.GroupBy(s => s.Section)
                .Select(g => new SectionStatusDto
                {
                    Name = g.Key,
                    Spots = g.OrderBy(s => s.Position).Select(s => new ParkingSpotDto
                    {
                        Code = s.Code,
                        Type = s.Type,
                        IsOccupied = s.IsOccupied,
                        VehicleType = s.Vehicle?.Type
                    }).ToList()
                }).OrderBy(s => s.Name).ToList()
        };

        return status;
    }

    // PostgreSQL error code 40001 = serialization_failure
    private static bool IsSerializationFailure(DbUpdateException ex)
        => ex.InnerException?.Data["SqlState"]?.ToString() == "40001";

    private static bool AreConsecutive(List<ParkingSpot> spots)
    {
        var positions = spots.Select(s => s.Position).OrderBy(p => p).ToList();
        for (int i = 1; i < positions.Count; i++)
            if (positions[i] != positions[i - 1] + 1) return false;
        return true;
    }
}
