using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace WebApplication3.Features.Shapes;

public static class ShapeEndpoints
{
    private const int MaxShapeBytes = 256 * 1024; // 256 KB

    public static IEndpointRouteBuilder MapShapeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/shapes");

        group.MapGet("/", async (IShapeRepository repo, CancellationToken ct) =>
        {
            var shapes = await repo.ListAsync(ct);
            return Results.Ok(shapes);
        });

        group.MapPost("/", async (
            HttpRequest request,
            IShapeStorage storage,
            IShapeRepository repo,
            CancellationToken ct) =>
        {
            try
            {
                var form = await request.ReadFormAsync(ct);
                var file = form.Files.GetFile("file");
                var payload = form["payload"].ToString();
                var name = form["name"].FirstOrDefault() ?? file?.FileName ?? "custom-shape";
                if (name.Length > 120) name = name[..120];

                byte[] rawBytes;
                if (file is not null && file.Length > 0)
                {
                    if (file.Length > MaxShapeBytes)
                        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

                    await using var ms = new MemoryStream();
                    await file.CopyToAsync(ms, ct);
                    rawBytes = ms.ToArray();
                }
                else if (!string.IsNullOrWhiteSpace(payload))
                {
                    rawBytes = Encoding.UTF8.GetBytes(payload);
                    if (rawBytes.Length > MaxShapeBytes)
                        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
                }
                else
                {
                    return Results.BadRequest(new { error = "Missing shape file or payload." });
                }

                var rawText = Encoding.UTF8.GetString(rawBytes);
                var requestedFormat = form["format"].ToString();
                var format = requestedFormat.Equals("geojson", StringComparison.OrdinalIgnoreCase) ||
                             rawText.TrimStart().StartsWith('{')
                    ? ShapeFormat.GeoJson
                    : ShapeFormat.Svg;

                var (clean, bbox) = format == ShapeFormat.Svg
                    ? ShapeProcessor.SanitizeSvg(rawText)
                    : ShapeProcessor.ParseGeoJsonPolygon(rawText);

                var cleanBytes = Encoding.UTF8.GetBytes(clean);
                var sha256 = Convert.ToHexString(SHA256.HashData(cleanBytes)).ToLowerInvariant();

                var existing = await repo.FindByHashAsync(sha256, ct);
                if (existing is not null)
                    return Results.Ok(new { deduplicated = true, shape = existing });

                var id = $"shp_{Guid.NewGuid():N}"[..20];
                var ext = format == ShapeFormat.Svg ? "svg" : "geojson";
                var storageKey = $"shapes/{id}.{ext}";
                var contentType = format == ShapeFormat.Svg ? "image/svg+xml" : "application/geo+json";

                await storage.PutAsync(storageKey, cleanBytes, contentType, ct);

                var record = new ShapeRecord(
                    id, name, format, sha256, cleanBytes.Length, bbox, storageKey, DateTimeOffset.UtcNow);

                await repo.SaveAsync(record, ct);
                return Results.Created($"/api/shapes/{id}", new { deduplicated = false, shape = record });
            }
            catch (Exception ex) when (ex is ArgumentException or XmlException or JsonException)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapGet("/{id}/content", async (
            string id,
            bool? countView,
            HttpResponse response,
            IShapeStorage storage,
            IShapeRepository repo,
            CancellationToken ct) =>
        {
            var record = await repo.GetAsync(id, ct);
            if (record is null) return Results.NotFound();

            var data = await storage.GetAsync(record.StorageKey, ct);
            if (data is null) return Results.NotFound();

            var shouldIncrement = countView == true;
            int? updatedCount = null;

            if (shouldIncrement)
            {
                updatedCount = await repo.IncrementViewCountAsync(id, ct);
                response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            }
            else
            {
                // Avoid caching stale previews across edits/deletes during development
                response.Headers.CacheControl = "no-cache";
            }

            response.Headers["X-Content-Type-Options"] = "nosniff";
            if (updatedCount.HasValue)
                response.Headers["X-Shape-View-Count"] = updatedCount.Value.ToString();

            var contentType = record.Format == ShapeFormat.Svg
                ? "image/svg+xml; charset=utf-8"
                : "application/geo+json; charset=utf-8";

            return Results.Bytes(data, contentType);
        });

        group.MapDelete("/{id}", async (
            string id,
            IShapeStorage storage,
            IShapeRepository repo,
            CancellationToken ct) =>
        {
            var record = await repo.GetAsync(id, ct);
            if (record is null) return Results.NotFound();

            var deleted = await repo.DeleteAsync(id, ct);
            if (!deleted) return Results.NotFound();

            await storage.DeleteAsync(record.StorageKey, ct);
            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole("Admin"));

        return app;
    }

}