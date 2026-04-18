using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Mappings;

public class ParkingSpotMapping : IEntityTypeConfiguration<ParkingSpot>
{
    public void Configure(EntityTypeBuilder<ParkingSpot> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Code).IsRequired().HasMaxLength(10);
        builder.Property(s => s.Section).IsRequired().HasMaxLength(5);
        builder.Property(s => s.Position).IsRequired();
        builder.Property(s => s.Type).IsRequired();
        builder.Property(s => s.IsOccupied).IsRequired();

        builder.HasIndex(s => s.Code).IsUnique();

        builder.HasOne(s => s.ParkingLot)
            .WithMany(p => p.Spots)
            .HasForeignKey(s => s.ParkingLotId);

        builder.HasOne(s => s.Vehicle)
            .WithMany()
            .HasForeignKey(s => s.VehicleId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
