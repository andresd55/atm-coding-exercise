using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ATM.IntegrationTests;

// Hosts the real API against an isolated SQLite file so every test starts
// from the migrated and seeded schema.
public sealed class AtmApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath;
    private readonly bool _ownsDatabase;

    public AtmApiFactory(string? databasePath = null)
    {
        _ownsDatabase = databasePath is null;
        _databasePath = databasePath
            ?? Path.Combine(Path.GetTempPath(), $"atm-tests-{Guid.NewGuid():N}.db");
    }

    public string DatabasePath => _databasePath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Pooling is disabled so the file is released as soon as the host stops.
        builder.UseSetting(
            "ConnectionStrings:ATM",
            $"Data Source={_databasePath};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _ownsDatabase)
        {
            File.Delete(_databasePath);
        }
    }
}
