using Application.Exceptions;
using Application.Services.Parkings;
using Application.Services.Parkings.Dtos;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;
using System.Linq.Expressions;

namespace Tests.Application;

public class ParkingServiceTests
{
    private readonly IParkingSpotRepository _spotRepository;
    private readonly IRepository<ParkingLot> _lotRepository;
    private readonly IRepository<Vehicle> _vehicleRepository;
    private readonly ParkingService _sut;

    public ParkingServiceTests()
    {
        _spotRepository = Substitute.For<IParkingSpotRepository>();
        _lotRepository = Substitute.For<IRepository<ParkingLot>>();
        _vehicleRepository = Substitute.For<IRepository<Vehicle>>();
        _sut = new ParkingService(_spotRepository, _lotRepository, _vehicleRepository);
    }

    // --- ParkAsync ---

    [Fact]
    public async Task ParkAsync_SpotNotFound_ThrowsNotFound()
    {
        _spotRepository.GetByCodeAsync("X1").Returns((ParkingSpot?)null);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("X1", VehicleType.Car));

        Assert.Equal(System.Net.HttpStatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task ParkAsync_SpotAlreadyOccupied_ThrowsConflict()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = true };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("B1", VehicleType.Car));

        Assert.Equal(System.Net.HttpStatusCode.Conflict, ex.StatusCode);
    }

    [Fact]
    public async Task ParkAsync_CarInMotorcycleSpot_ThrowsBadRequest()
    {
        var spot = new ParkingSpot { Code = "A1", Type = SpotType.Motorcycle, IsOccupied = false };
        _spotRepository.GetByCodeAsync("A1").Returns(spot);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("A1", VehicleType.Car));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, ex.StatusCode);
    }

    [Fact]
    public async Task ParkAsync_CarInRegularSpot_Succeeds()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = false };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var result = await _sut.ParkAsync("B1", VehicleType.Car);

        Assert.True(result.Success);
        Assert.Contains("B1", result.AffectedSpotCodes);
    }

    [Fact]
    public async Task ParkAsync_MotorcycleInAnySpotType_Succeeds()
    {
        foreach (var spotType in new[] { SpotType.Motorcycle, SpotType.Regular, SpotType.Van })
        {
            var spot = new ParkingSpot { Code = "A1", Type = spotType, IsOccupied = false };
            _spotRepository.GetByCodeAsync("A1").Returns(spot);

            var result = await _sut.ParkAsync("A1", VehicleType.Motorcycle);

            Assert.True(result.Success);
        }
    }

    [Fact]
    public async Task ParkAsync_VanInVanSpot_OccupiesSingleSpot()
    {
        var spot = new ParkingSpot { Code = "C1", Type = SpotType.Van, IsOccupied = false };
        _spotRepository.GetByCodeAsync("C1").Returns(spot);

        var result = await _sut.ParkAsync("C1", VehicleType.Van);

        Assert.True(result.Success);
        Assert.Single(result.AffectedSpotCodes);
        Assert.Contains("C1", result.AffectedSpotCodes);
    }

    [Fact]
    public async Task ParkAsync_VanInRegularSpot_NotEnoughConsecutive_ThrowsConflict()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = false, Section = "B", Position = 1 };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        // Only 2 consecutive spots available instead of 3
        var consecutive = new List<ParkingSpot>
        {
            new() { Code = "B1", Section = "B", Position = 1, Type = SpotType.Regular },
            new() { Code = "B2", Section = "B", Position = 2, Type = SpotType.Regular }
        };
        _spotRepository.GetConsecutiveSpotsAsync("B", 1, 3).Returns(consecutive);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("B1", VehicleType.Van));

        Assert.Equal(System.Net.HttpStatusCode.Conflict, ex.StatusCode);
    }

    [Fact]
    public async Task ParkAsync_VanInRegularSpot_OneConsecutiveOccupied_ThrowsConflict()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = false, Section = "B", Position = 1 };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var consecutive = new List<ParkingSpot>
        {
            new() { Code = "B1", Section = "B", Position = 1, Type = SpotType.Regular, IsOccupied = false },
            new() { Code = "B2", Section = "B", Position = 2, Type = SpotType.Regular, IsOccupied = true },
            new() { Code = "B3", Section = "B", Position = 3, Type = SpotType.Regular, IsOccupied = false }
        };
        _spotRepository.GetConsecutiveSpotsAsync("B", 1, 3).Returns(consecutive);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("B1", VehicleType.Van));

        Assert.Equal(System.Net.HttpStatusCode.Conflict, ex.StatusCode);
    }

    [Fact]
    public async Task ParkAsync_VanInRegularSpot_ThreeConsecutive_OccupiesAllThree()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = false, Section = "B", Position = 1 };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var consecutive = new List<ParkingSpot>
        {
            new() { Code = "B1", Section = "B", Position = 1, Type = SpotType.Regular, IsOccupied = false },
            new() { Code = "B2", Section = "B", Position = 2, Type = SpotType.Regular, IsOccupied = false },
            new() { Code = "B3", Section = "B", Position = 3, Type = SpotType.Regular, IsOccupied = false }
        };
        _spotRepository.GetConsecutiveSpotsAsync("B", 1, 3).Returns(consecutive);
        _spotRepository.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
            .Returns(Substitute.For<IDbContextTransaction>());

        var result = await _sut.ParkAsync("B1", VehicleType.Van);

        Assert.True(result.Success);
        Assert.Equal(3, result.AffectedSpotCodes.Count);
        Assert.Equal(new[] { "B1", "B2", "B3" }, result.AffectedSpotCodes);
        Assert.All(consecutive, s => Assert.True(s.IsOccupied));
        Assert.True(consecutive.Select(s => s.GroupVehicleId).Distinct().Count() == 1);
    }

    [Fact]
    public async Task ParkAsync_VanInRegularSpot_NonConsecutivePositions_ThrowsConflict()
    {
        var spot = new ParkingSpot { Code = "B1", Type = SpotType.Regular, IsOccupied = false, Section = "B", Position = 1 };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        // B1, B2, B4 — gap at position 3
        var nonConsecutive = new List<ParkingSpot>
        {
            new() { Code = "B1", Section = "B", Position = 1, Type = SpotType.Regular, IsOccupied = false },
            new() { Code = "B2", Section = "B", Position = 2, Type = SpotType.Regular, IsOccupied = false },
            new() { Code = "B4", Section = "B", Position = 4, Type = SpotType.Regular, IsOccupied = false }
        };
        _spotRepository.GetConsecutiveSpotsAsync("B", 1, 3).Returns(nonConsecutive);
        _spotRepository.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
            .Returns(Substitute.For<IDbContextTransaction>());

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.ParkAsync("B1", VehicleType.Van));

        Assert.Equal(System.Net.HttpStatusCode.Conflict, ex.StatusCode);
    }

    // --- UnparkAsync ---

    [Fact]
    public async Task UnparkAsync_SpotNotFound_ThrowsNotFound()
    {
        _spotRepository.GetByCodeAsync("X1").Returns((ParkingSpot?)null);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.UnparkAsync("X1"));

        Assert.Equal(System.Net.HttpStatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task UnparkAsync_SpotAlreadyFree_ThrowsBadRequest()
    {
        var spot = new ParkingSpot { Code = "B1", IsOccupied = false };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var ex = await Assert.ThrowsAsync<ServiceException>(() =>
            _sut.UnparkAsync("B1"));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, ex.StatusCode);
    }

    [Fact]
    public async Task UnparkAsync_SingleSpot_FreesSpot()
    {
        var vehicle = new Vehicle { Type = VehicleType.Car };
        var spot = new ParkingSpot { Code = "B1", IsOccupied = true, VehicleId = vehicle.Id, Vehicle = vehicle };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var result = await _sut.UnparkAsync("B1");

        Assert.True(result.Success);
        Assert.Contains("B1", result.AffectedSpotCodes);
        Assert.False(spot.IsOccupied);
    }

    // --- GetStatusAsync ---

    [Fact]
    public async Task GetStatusAsync_ReturnsCorrectCapacityAndAvailability()
    {
        var lot = new ParkingLot { Name = "Main City Parking", TotalCapacity = 3 };
        _lotRepository.FirstAsync(Arg.Any<Expression<Func<ParkingLot, bool>>>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(lot);

        var vehicle = new Vehicle { Type = VehicleType.Car };
        var spots = new List<ParkingSpot>
        {
            new() { Code = "B1", Section = "B", Position = 1, Type = SpotType.Regular, IsOccupied = true, ParkingLotId = lot.Id, Vehicle = vehicle },
            new() { Code = "B2", Section = "B", Position = 2, Type = SpotType.Regular, IsOccupied = false, ParkingLotId = lot.Id },
            new() { Code = "A1", Section = "A", Position = 1, Type = SpotType.Motorcycle, IsOccupied = false, ParkingLotId = lot.Id }
        };
        _spotRepository.GetAsync(Arg.Any<Expression<Func<ParkingSpot, bool>>>(), Arg.Any<Func<IQueryable<ParkingSpot>, IQueryable<ParkingSpot>>>(), Arg.Any<CancellationToken>())
            .Returns(spots);

        var result = await _sut.GetStatusAsync();

        Assert.Equal("Main City Parking", result.Name);
        Assert.Equal(3, result.TotalCapacity);
        Assert.Equal(1, result.OccupiedSpots);
        Assert.Equal(2, result.AvailableSpots);
        Assert.Equal(2, result.Sections.Count);
        Assert.Equal(2, result.SpotsByType.Count);

        var regularType = result.SpotsByType.First(t => t.Type == "Regular");
        Assert.Equal(2, regularType.Total);
        Assert.Equal(1, regularType.Available);

        var sectionB = result.Sections.First(s => s.Name == "B");
        Assert.Equal(VehicleType.Car, sectionB.Spots.First(s => s.Code == "B1").VehicleType);
        Assert.Null(sectionB.Spots.First(s => s.Code == "B2").VehicleType);
    }

    [Fact]
    public async Task UnparkAsync_VanGroup_FreesAllThreeSpots()
    {
        var groupId = Guid.NewGuid();
        var vehicle = new Vehicle { Type = VehicleType.Van };
        var spot = new ParkingSpot { Code = "B1", IsOccupied = true, VehicleId = vehicle.Id, GroupVehicleId = groupId };
        _spotRepository.GetByCodeAsync("B1").Returns(spot);

        var groupSpots = new List<ParkingSpot>
        {
            new() { Code = "B1", IsOccupied = true, GroupVehicleId = groupId },
            new() { Code = "B2", IsOccupied = true, GroupVehicleId = groupId },
            new() { Code = "B3", IsOccupied = true, GroupVehicleId = groupId }
        };
        _spotRepository.GetSpotsByGroupVehicleIdAsync(groupId).Returns(groupSpots);

        var result = await _sut.UnparkAsync("B1");

        Assert.True(result.Success);
        Assert.Equal(3, result.AffectedSpotCodes.Count);
        Assert.All(groupSpots, s => Assert.False(s.IsOccupied));
    }
}
