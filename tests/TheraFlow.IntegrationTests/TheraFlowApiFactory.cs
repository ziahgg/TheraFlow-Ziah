using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using TheraFlow.Api.Data;

namespace TheraFlow.IntegrationTests;

/// <summary>
/// Spins up the full Api host (Program) against a throwaway Postgres database on the same
/// Docker instance docker-compose.yml provisions for local dev. Each factory instance gets its
/// own randomly-named database, created and migrated in <see cref="InitializeAsync"/> and
/// dropped in <see cref="IAsyncLifetime.DisposeAsync"/> — tests never touch the dev database.
///
/// Runs with ASPNETCORE_ENVIRONMENT=Development on purpose: that's what makes Program.cs run
/// IdentitySeeder on startup, so tests get the same therapist@/admin@/billing@theraflow.dev
/// seeded users (password "P@ssword123!") the dev environment uses, without duplicating that
/// setup here.
/// </summary>
public class TheraFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string AdminConnectionString =
        "Host=localhost;Port=5433;Database=postgres;Username=theraflow;Password=theraflow_dev_password";

    private readonly string _databaseName = $"theraflow_test_{Guid.NewGuid():N}";

    public CapturingLoggerProvider LogCapture { get; } = new();

    private string ConnectionString =>
        $"Host=localhost;Port=5433;Database={_databaseName};Username=theraflow;Password=theraflow_dev_password";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = ConnectionString,
                ["Billing:SessionRate"] = "150.00",
            });
        });

        builder.ConfigureLogging(logging => logging.AddProvider(LogCapture));
    }

    public async Task InitializeAsync()
    {
        await using (var connection = new NpgsqlConnection(AdminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{_databaseName}\"";
            await command.ExecuteNonQueryAsync();
        }

        // Migrate with a standalone context, constructed outside DI, BEFORE anything touches
        // Services/Server. Program.cs runs IdentitySeeder during host startup (on first access
        // of Services), which needs the schema to already exist — accessing Services here first
        // would start that seeding against an empty database and fail.
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString);
        await using (var migrationContext = new AppDbContext(optionsBuilder.Options))
        {
            await migrationContext.Database.MigrateAsync();
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await ((IAsyncDisposable)this).DisposeAsync();

        await using var connection = new NpgsqlConnection(AdminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }
}
