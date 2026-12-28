using Microsoft.EntityFrameworkCore;

namespace RoomieMatch.Infrastructure.Persistence;

/// <summary>
/// Shared EF Core DbContext. Each developer only adds their module's DbSet properties here;
/// entity mappings live in separate IEntityTypeConfiguration files under Persistence/Configurations/.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // [Dev 1] Auth & Matching DbSets will be added here (e.g., AppUsers, StudentLifestyleProfiles, SwipeDecisions, MatchPairs)

    // [Dev 2] Listings & Billing DbSets will be added here (e.g., BoardingHouses, Rooms, MonthlyBills)

    // [Dev 3] Escrow & E-Contract DbSets will be added here (e.g., EscrowTransactions, EscrowAuditLogs, EContracts)

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.ApplySnakeCaseNaming();
    }
}
