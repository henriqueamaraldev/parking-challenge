using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database.Repositories;

public interface IParkingSpotRepository : IRepository<ParkingSpot>
{
    Task<ParkingSpot?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IEnumerable<ParkingSpot>> GetConsecutiveSpotsAsync(string section, int startPosition, int count, CancellationToken cancellationToken = default);
    Task<IEnumerable<ParkingSpot>> GetSpotsByGroupVehicleIdAsync(Guid groupVehicleId, CancellationToken cancellationToken = default);
}

public class ParkingSpotRepository : Repository<ParkingSpot>, IParkingSpotRepository
{
    public ParkingSpotRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<ParkingSpot?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(s => s.Vehicle)
            .FirstOrDefaultAsync(s => s.Code == code, cancellationToken);
    }

    public async Task<IEnumerable<ParkingSpot>> GetConsecutiveSpotsAsync(string section, int startPosition, int count, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(s => s.Section == section && s.Position >= startPosition && s.Position < startPosition + count)
            .OrderBy(s => s.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ParkingSpot>> GetSpotsByGroupVehicleIdAsync(Guid groupVehicleId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(s => s.GroupVehicleId == groupVehicleId)
            .ToListAsync(cancellationToken);
    }
}
