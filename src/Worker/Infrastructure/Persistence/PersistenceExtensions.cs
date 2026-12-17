using Application.Interfaces;
using Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Worker.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.Host) &&
                options.Port > 0 && options.Port <= 65535 &&
                !string.IsNullOrWhiteSpace(options.Name) &&
                !string.IsNullOrWhiteSpace(options.User) &&
                !string.IsNullOrWhiteSpace(options.Password),
                "Database configuration is incomplete.")
            .ValidateOnStart();

        services.AddDbContext<JobDbContext>((serviceProvider, options) =>
        {
            var databaseOptions = serviceProvider
                .GetRequiredService<IOptions<DatabaseOptions>>()
                .Value;

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = databaseOptions.Host,
                Port = databaseOptions.Port,
                Database = databaseOptions.Name,
                Username = databaseOptions.User,
                Password = databaseOptions.Password
            }.ConnectionString;

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IJobDbContext>(provider => provider.GetRequiredService<JobDbContext>());

        return services;
    }

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<JobDbContext>();

        await db.Database.MigrateAsync();
    }
}
