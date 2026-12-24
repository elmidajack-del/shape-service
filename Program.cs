using Microsoft.EntityFrameworkCore;
using WebApplication3.Features.Shapes;

var builder = WebApplication.CreateBuilder(args);

var appDataPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(appDataPath);

var shapesConnection =
    builder.Configuration.GetConnectionString("ShapesDb")
    ?? $"Data Source={Path.Combine(appDataPath, "shapes.db")}";

builder.Services.AddDbContext<ShapesDbContext>(options =>
    options.UseSqlite(shapesConnection));

builder.Services.AddSingleton<IShapeStorage, LocalShapeStorage>();
builder.Services.AddScoped<IShapeRepository, EfShapeRepository>();

builder.Services.AddAuthorization();
builder.Services.AddRazorPages();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var shapesDb = scope.ServiceProvider.GetRequiredService<ShapesDbContext>();
    await shapesDb.Database.EnsureCreatedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();
app.MapShapeEndpoints();

await app.RunAsync();