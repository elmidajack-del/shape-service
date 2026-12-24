namespace WebApplication3.Features.Shapes;

public enum ShapeFormat
{
    Svg,
    GeoJson
}

public sealed record BoundingBox(
    double MinX,
    double MinY,
    double MaxX,
    double MaxY
);

public sealed record ShapeRecord(
    string Id,
    string Name,
    ShapeFormat Format,
    string Sha256,
    int Bytes,
    BoundingBox BBox,
    string StorageKey,
    DateTimeOffset CreatedAt,
    int ViewCount = 0
);

// ShapeContracts.cs

public interface IShapeRepository
{
    Task SaveAsync(ShapeRecord record, CancellationToken ct = default);
    Task<ShapeRecord?> FindByHashAsync(string sha256, CancellationToken ct = default);
    Task<ShapeRecord?> GetAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<ShapeRecord>> ListAsync(CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int?> IncrementViewCountAsync(string id, CancellationToken ct = default);
}
public interface IShapeStorage
{
    Task PutAsync(string key, byte[] body, string contentType, CancellationToken ct = default);
    Task<byte[]?> GetAsync(string key, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
}