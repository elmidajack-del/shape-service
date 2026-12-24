using Microsoft.EntityFrameworkCore;

namespace WebApplication3.Features.Shapes;

[Index(nameof(Sha256), IsUnique = true)]
public sealed class ShapeEntity
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ShapeFormat Format { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public int Bytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int ViewCount { get; set; }

    public double BBoxMinX { get; set; }
    public double BBoxMinY { get; set; }
    public double BBoxMaxX { get; set; }
    public double BBoxMaxY { get; set; }

    public string StorageKey { get; set; } = string.Empty;

    public ShapeRecord ToRecord() => new(
        Id,
        Name,
        Format,
        Sha256,
        Bytes,
        new BoundingBox(BBoxMinX, BBoxMinY, BBoxMaxX, BBoxMaxY),
        StorageKey,
        CreatedAt,
        ViewCount
    );

    public static ShapeEntity FromRecord(ShapeRecord record) => new()
    {
        Id = record.Id,
        Name = record.Name,
        Format = record.Format,
        Sha256 = record.Sha256,
        Bytes = record.Bytes,
        BBoxMinX = record.BBox.MinX,
        BBoxMinY = record.BBox.MinY,
        BBoxMaxX = record.BBox.MaxX,
        BBoxMaxY = record.BBox.MaxY,
        StorageKey = record.StorageKey,
        CreatedAt = record.CreatedAt,
        ViewCount = record.ViewCount
    };
}