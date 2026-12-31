using Microsoft.EntityFrameworkCore;

namespace ValHelpApi.ModuleFunRun;

public static class FunRunActivate
{
    public static void AddFunRun(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<FunRunChecks>();
        services.AddHostedService<FunRunSchedule>();
        FunRunEndpoints.AddRateLimit(services);
    }

    public static void MapEndpointsFunRun(this WebApplication app) => FunRunEndpoints.Map(app);

    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<FunRunEvent>().ToTable("funrun_events");
        e.Property(x => x.Rules).HasColumnType("jsonb");
        e.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.EventId);
        var entry = modelBuilder.Entity<FunRunEntry>().ToTable("funrun_entries");
        entry.HasKey(x => new { x.EventId, x.UserId });
        entry.Property(x => x.Log).HasColumnType("jsonb");
        var path = modelBuilder.Entity<FunRunPath>().ToTable("funrun_paths");
        path.HasKey(x => new { x.EventId, x.UserId });
        modelBuilder.Entity<FunRunPlayer>().ToTable("funrun_players").HasKey(x => x.UserId);
        modelBuilder.Entity<FunRunPlayer>().Property(x => x.UserId).ValueGeneratedNever();
    }
}
