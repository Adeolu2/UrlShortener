using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=urls.db"));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.MapPost("/shorten", async (ShortenRequest req, AppDbContext db, HttpContext ctx) =>
{
    if (!Uri.TryCreate(req.Url, UriKind.Absolute, out _))
        return Results.BadRequest("Invalid URL.");

    var existing = await db.ShortenedUrls.FirstOrDefaultAsync(u => u.OriginalUrl == req.Url);
    if (existing is not null)
        return Results.Ok(new { shortUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}/{existing.ShortCode}" });

    var code = GenerateCode();
    db.ShortenedUrls.Add(new ShortenedUrl { OriginalUrl = req.Url, ShortCode = code });
    await db.SaveChangesAsync();

    return Results.Ok(new { shortUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}/{code}" });
});

app.MapGet("/{code}", async (string code, AppDbContext db) =>
{
    var entry = await db.ShortenedUrls.FirstOrDefaultAsync(u => u.ShortCode == code);
    return entry is null ? Results.NotFound() : Results.Redirect(entry.OriginalUrl, permanent: true);
});

app.Run();

static string GenerateCode(int length = 7) =>
    Convert.ToBase64String(Guid.NewGuid().ToByteArray())
        .Replace("/", "_").Replace("+", "-")[..length];

record ShortenRequest(string Url);