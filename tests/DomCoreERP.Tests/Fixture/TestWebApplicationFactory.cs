using DomCoreERP.Repository;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomCoreERP.Tests.Fixture;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"DomCoreERP_Test_{Guid.NewGuid():N}";
    private readonly string _saPassword =
        Environment.GetEnvironmentVariable("DOMCORETEST_SA_PASSWORD")
        ?? throw new InvalidOperationException(
            "Set DOMCORETEST_SA_PASSWORD environment variable to your SQL Server sa password.");

    private string MasterConnectionString =>
        $"Server=localhost,1433;Database=master;User Id=sa;Password={_saPassword};TrustServerCertificate=True";

    private string TestConnectionString =>
        $"Server=localhost,1433;Database={_dbName};User Id=sa;Password={_saPassword};TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<DomCoreContext>));
            if (descriptor is not null) services.Remove(descriptor);

            services.AddDbContext<DomCoreContext>(options =>
                options.UseSqlServer(TestConnectionString));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                using var conn = new SqlConnection(MasterConnectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText =
                    $"IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'{_dbName}') " +
                    $"BEGIN ALTER DATABASE [{_dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    $"DROP DATABASE [{_dbName}]; END";
                cmd.ExecuteNonQuery();
            }
            catch(Exception ex)
            {
               Console.Error.WriteLine(
                $"[TEST CLEANUP FAILED] Could not drop test DB '{_dbName}': {ex.Message}\n" +
                $"Drop manually: DROP DATABASE [{_dbName}];");            }
        }
        base.Dispose(disposing);
    }
}

[CollectionDefinition("TestApi")]
public class TestApiCollection : ICollectionFixture<TestWebApplicationFactory> { }
