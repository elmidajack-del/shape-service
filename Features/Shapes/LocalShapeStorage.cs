namespace WebApplication3.Features.Shapes;

public sealed class LocalShapeStorage : IShapeStorage
{
    private readonly string _rootPath;

    public LocalShapeStorage(IWebHostEnvironment env)
    {
        _rootPath = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(Path.Combine(_rootPath, "shapes"));
    }

    public async Task PutAsync(string key, byte[] body, string contentType, CancellationToken ct = default)
    {
        var fullPath = ResolveSafePath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, body, ct);
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken ct = default)
    {
        var fullPath = ResolveSafePath(key);
        if (!File.Exists(fullPath)) return null;
        return await File.ReadAllBytesAsync(fullPath, ct);
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var fullPath = ResolveSafePath(key);
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string key)
    {
        var normalized = key.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, normalized));

        if (!combined.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage key path.");

        return combined;
    }
}