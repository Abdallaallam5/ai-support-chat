using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Abstractions;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Persistence;

/// <summary>Bound from "AdminSeed": the first admin account, created on startup if it doesn't exist.</summary>
public class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync(ct);
        }
        else
        {
            // Convenience for the first run. Prefer: dotnet ef migrations add InitialCreate
            logger.LogWarning("No EF Core migrations found — creating the database with EnsureCreated().");
            await db.Database.EnsureCreatedAsync(ct);
        }

        var seed = sp.GetRequiredService<IOptions<AdminSeedOptions>>().Value;
        if (string.IsNullOrWhiteSpace(seed.Email) || string.IsNullOrWhiteSpace(seed.Password))
            return;

        var email = User.NormalizeEmail(seed.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return;

        var hasher = sp.GetRequiredService<IPasswordHasher>();
        db.Users.Add(new User(seed.FullName ?? "Acme Admin", email, hasher.Hash(seed.Password), UserRole.Admin));
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded admin account {Email}", email);
    }
}
