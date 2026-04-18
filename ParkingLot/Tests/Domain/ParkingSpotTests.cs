using Domain.Entities;
using Domain.Enums;

namespace Tests.Domain;

public class ParkingSpotTests
{
    [Fact]
    public void CanAcceptVehicle_Motorcycle_ShouldReturnTrueForAllSpotTypes()
    {
        // Arrange
        var motorcycleSpot = new ParkingSpot { Type = SpotType.Motorcycle };
        var regularSpot = new ParkingSpot { Type = SpotType.Regular };
        var vanSpot = new ParkingSpot { Type = SpotType.Van };

        // Act & Assert
        Assert.True(motorcycleSpot.CanAcceptVehicle(VehicleType.Motorcycle));
        Assert.True(regularSpot.CanAcceptVehicle(VehicleType.Motorcycle));
        Assert.True(vanSpot.CanAcceptVehicle(VehicleType.Motorcycle));
    }

    [Fact]
    public void CanAcceptVehicle_Car_ShouldReturnTrueForRegularAndVanSpots()
    {
        // Arrange
        var motorcycleSpot = new ParkingSpot { Type = SpotType.Motorcycle };
        var regularSpot = new ParkingSpot { Type = SpotType.Regular };
        var vanSpot = new ParkingSpot { Type = SpotType.Van };

        // Act & Assert
        Assert.False(motorcycleSpot.CanAcceptVehicle(VehicleType.Car));
        Assert.True(regularSpot.CanAcceptVehicle(VehicleType.Car));
        Assert.True(vanSpot.CanAcceptVehicle(VehicleType.Car));
    }

    [Fact]
    public void Park_ShouldSetOccupiedAndVehicleId()
    {
        // Arrange
        var spot = new ParkingSpot { Code = "A1", Type = SpotType.Regular };
        var vehicle = new Vehicle { Type = VehicleType.Car };

        // Act
        spot.Park(vehicle);

        // Assert
        Assert.True(spot.IsOccupied);
        Assert.Equal(vehicle.Id, spot.VehicleId);
    }

    [Fact]
    public void Park_AlreadyOccupied_ShouldThrowException()
    {
        // Arrange
        var spot = new ParkingSpot { IsOccupied = true };
        var vehicle = new Vehicle { Type = VehicleType.Car };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => spot.Park(vehicle));
    }

    [Fact]
    public void Unpark_ShouldClearOccupiedAndVehicleId()
    {
        // Arrange
        var vehicle = new Vehicle { Type = VehicleType.Car };
        var spot = new ParkingSpot { Code = "A1", IsOccupied = true, VehicleId = vehicle.Id, Vehicle = vehicle };

        // Act
        spot.Unpark();

        // Assert
        Assert.False(spot.IsOccupied);
        Assert.Null(spot.VehicleId);
        Assert.Null(spot.Vehicle);
    }
}
