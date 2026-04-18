using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.ParkingLots.AnyAsync())
            return;

        var parkingLot = new ParkingLot
        {
            Name = "Main City Parking"
        };

        await context.ParkingLots.AddAsync(parkingLot);

        var spots = new List<ParkingSpot>();

        // Section A: 10 Motorcycle spots
        for (int i = 1; i <= 10; i++)
        {
            spots.Add(new ParkingSpot
            {
                Code = $"A{i}",
                Section = "A",
                Position = i,
                Type = SpotType.Motorcycle,
                ParkingLotId = parkingLot.Id
            });
        }

        // Section B: 20 Regular spots
        for (int i = 1; i <= 20; i++)
        {
            spots.Add(new ParkingSpot
            {
                Code = $"B{i}",
                Section = "B",
                Position = i,
                Type = SpotType.Regular,
                ParkingLotId = parkingLot.Id
            });
        }

        // Section C: 10 Van spots
        for (int i = 1; i <= 10; i++)
        {
            spots.Add(new ParkingSpot
            {
                Code = $"C{i}",
                Section = "C",
                Position = i,
                Type = SpotType.Van,
                ParkingLotId = parkingLot.Id
            });
        }

        // Section D: 10 Regular spots (extra for van testing)
        for (int i = 1; i <= 10; i++)
        {
            spots.Add(new ParkingSpot
            {
                Code = $"D{i}",
                Section = "D",
                Position = i,
                Type = SpotType.Regular,
                ParkingLotId = parkingLot.Id
            });
        }

        parkingLot.TotalCapacity = spots.Count;

        await context.ParkingSpots.AddRangeAsync(spots);
        await context.SaveChangesAsync();
    }
}
