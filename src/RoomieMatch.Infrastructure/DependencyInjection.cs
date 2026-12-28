using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Infrastructure.Persistence;
using RoomieMatch.Infrastructure.Stubs;

namespace RoomieMatch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration.GetValue<string>("Database:Provider") ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=roomiematch-dev.db";

        services.AddDbContext<AppDbContext>(options =>
        {
            if (string.Equals(provider, "PostgreSql", StringComparison.OrdinalIgnoreCase))
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });

        services.AddScoped<IRoomReadService, StubRoomReadService>();
        services.AddScoped<IRoomReservationGuard, StubRoomReservationGuard>();
        return services;
    }

    // [Dev 1] Register Auth, Dual-Profile, Matching, and Internal Chat services here.
    public static IServiceCollection AddAuthAndMatchingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }

    // [Dev 2] Register BoardingHouse, Room, Billing, SafeMediaStorage, and real IRoomReadService here.
    public static IServiceCollection AddListingsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }

    // [Dev 3] Register Escrow, E-Contract, VietQR, PDF, and real IRoomReservationGuard here.
    public static IServiceCollection AddEscrowModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
