using Domain.Entities;
using Infrastructure.Database.Mappings;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ParkingLot> ParkingLots { get; set; }
    public DbSet<ParkingSpot> ParkingSpots { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ParkingLotMapping());
        modelBuilder.ApplyConfiguration(new ParkingSpotMapping());
        modelBuilder.ApplyConfiguration(new VehicleMapping());

        base.OnModelCreating(modelBuilder);
    }
}
