using Microsoft.EntityFrameworkCore;

namespace WebApplication3.Features.Shapes;

public sealed class EfShapeRepository(ShapesDbContext db) : IShapeRepository
{
    public async Task SaveAsync(ShapeRecord record, CancellationToken ct = default)
    {
        var entity = ShapeEntity.FromRecord(record);
        db.Shapes.Add(entity);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.Entry(entity).State = EntityState.Detached;

            var existing = await FindByHashAsync(record.Sha256, ct);
            if (existing is null)
                throw;
        }
    }

    public async Task<ShapeRecord?> FindByHashAsync(string sha256, CancellationToken ct = default)
    {
        var entity = await db.Shapes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Sha256 == sha256, ct);

        return entity?.ToRecord();
    }

    public async Task<ShapeRecord?> GetAsync(string id, CancellationToken ct = default)
    {
        var entity = await db.Shapes
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        return entity?.ToRecord();
    }

    public async Task<IReadOnlyList<ShapeRecord>> ListAsync(CancellationToken ct = default)
    {
        var entities = await db.Shapes
            .AsNoTracking()
            .ToListAsync(ct);

        return entities
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => e.ToRecord())
            .ToList();
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var deletedRows = await db.Shapes
            .Where(e => e.Id == id)
            .ExecuteDeleteAsync(ct);

        return deletedRows > 0;
    }
    public async Task<int?> IncrementViewCountAsync(string id, CancellationToken ct = default)
    {
        var updated = await db.Shapes
            .Where(e => e.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.ViewCount, e => e.ViewCount + 1), ct);

        if (updated == 0) return null;

        return await db.Shapes
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => (int?)e.ViewCount)
            .FirstOrDefaultAsync(ct);
    }
}