using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Comercial360.Adapters.Persistence;
using Comercial360.Application;
using Comercial360.Application.SecurityLogs;
using Comercial360.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Comercial360.RF02.Tests;

// Each test creates its own disposable database; existing application databases are never used.
public sealed class SecurityLogsTests : IAsyncLifetime
{
    private readonly string database = "Comercial360_RF02_tests_" + Guid.NewGuid().ToString("N");
    private string connectionString = string.Empty;
    private string masterConnectionString = string.Empty;
    private WebApplicationFactory<Program> factory = null!;
    private HttpClient client = null!;
    private static readonly Guid CustomerId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid ProductId = Guid.Parse("20000000-0000-0000-0000-000000000001");

    public async Task InitializeAsync()
    {
        var builder = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("RF02_TEST_SQLSERVER")
            ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        { InitialCatalog = "master" };
        masterConnectionString = builder.ConnectionString;
        await ExecuteAsync(masterConnectionString, $"CREATE DATABASE [{database}]");
        builder.InitialCatalog = database;
        connectionString = builder.ConnectionString;
        await RunScriptAsync("Comercial360.Database.sql");
        // Validate the upgrade is also safe when applied to the updated schema, more than once.
        await RunScriptAsync("002_RF02_SecurityLogs.sql");
        await RunScriptAsync("002_RF02_SecurityLogs.sql");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
            web.UseEnvironment("Development").UseSetting("ConnectionStrings:Comercial360", connectionString));
        client = factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (factory is not null) await factory.DisposeAsync();
        SqlConnection.ClearAllPools();
        await ExecuteAsync(masterConnectionString,
            $"ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]");
    }

    [Theory]
    [InlineData("Invoice")]
    [InlineData("BillOfSale")]
    public async Task ConfirmedSaleCreatesOnePersistentLogAndRetryDoesNotDuplicate(string documentType)
    {
        var key = Guid.NewGuid().ToString();
        var response = await RegisterAsync(key, documentType);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = (await response.Content.ReadFromJsonAsync<SaleResponse>())!;
        var retry = await RegisterAsync(key, documentType);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        Assert.Equal(sale.SaleId, (await retry.Content.ReadFromJsonAsync<SaleResponse>())!.SaleId);

        await using var db = OpenDb();
        var log = Assert.Single(await db.Set<SecurityLog>().AsNoTracking().ToListAsync());
        Assert.Equal(sale.SaleId, log.SaleId);
        Assert.Equal(sale.ElectronicDocumentId, log.ElectronicDocumentId);
        Assert.Equal(sale.CreatedAtUtc, log.CreatedAtUtc);
        Assert.Equal("Anónimo", log.Actor);
        Assert.Equal("SaleRegistered", log.EventType);
        Assert.False(string.IsNullOrWhiteSpace(log.TraceId));
        Assert.Equal(49m, (await db.Products.FindAsync(ProductId))!.Stock);
    }

    [Fact]
    public async Task InvalidSaleDoesNotCreateLog()
    {
        var response = await RegisterAsync(Guid.NewGuid().ToString(), quantity: 0);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.Set<SecurityLog>().ToListAsync());
        Assert.Empty(await db.Sales.ToListAsync());
    }

    [Fact]
    public async Task ReusedKeyWithDifferentDataDoesNotCreateAnotherLog()
    {
        var key = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(key)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await RegisterAsync(key, quantity: 2)).StatusCode);
        await using var db = OpenDb();
        Assert.Single(await db.Set<SecurityLog>().ToListAsync());
    }

    [Fact]
    public async Task AuditFailureRollsBackSaleStockDocumentAndOutbox()
    {
        await ExecuteAsync(connectionString,
            "CREATE TRIGGER RejectAudit ON dbo.SecurityLogs AFTER INSERT AS THROW 51000, 'Test audit failure', 1;");
        var response = await RegisterAsync(Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        await using var db = OpenDb();
        Assert.Empty(await db.Sales.ToListAsync());
        Assert.Empty(await db.ElectronicDocuments.ToListAsync());
        Assert.Empty(await db.OutboxMessages.ToListAsync());
        Assert.Empty(await db.StockMovements.ToListAsync());
        Assert.Empty(await db.Set<SecurityLog>().ToListAsync());
        Assert.Equal(50m, (await db.Products.FindAsync(ProductId))!.Stock);
    }

    [Fact]
    public async Task ReportUsesInclusivePeruDatesAndStablePagination()
    {
        // In UTC, the selected day is [05:00 on Nov 29, 05:00 on Nov 30).
        var start = new DateTimeOffset(2026, 11, 29, 5, 0, 0, TimeSpan.Zero);
        await AddLogAtAsync(start.AddTicks(-1));
        var first = await AddLogAtAsync(start);
        for (var i = 1; i < 50; i++) await AddLogAtAsync(start.AddMinutes(i));
        var last = await AddLogAtAsync(start.AddDays(1).AddTicks(-1));
        await AddLogAtAsync(start.AddDays(1));

        var report = await client.GetFromJsonAsync<SecurityLogReport>(
            "/api/security-logs?from=2026-11-29&to=2026-11-29");
        Assert.NotNull(report);
        Assert.Equal(51, report.TotalCount);
        Assert.Equal(50, report.Items.Count);
        Assert.Equal(last, report.Items.First().SaleId);
        var page2 = (await client.GetFromJsonAsync<SecurityLogReport>(
            "/api/security-logs?from=2026-11-29&to=2026-11-29&page=2"))!;
        Assert.Equal(first, Assert.Single(page2.Items).SaleId);
        Assert.Equal(51, page2.TotalCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?from=2026-11-29")]
    [InlineData("?from=invalid&to=2026-11-29")]
    [InlineData("?from=2026-11-30&to=2026-11-29")]
    [InlineData("?from=2026-11-29&to=2026-11-29&page=0")]
    [InlineData("?from=2026-11-29&to=2026-11-29&page=2147483647")]
    [InlineData("?from=2026-11-29&to=9999-12-31")]
    public async Task InvalidReportFiltersReturn400(string query)
    {
        var response = await client.GetAsync("/api/security-logs" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpgradeCreatesAuditTableWithoutChangingExistingSales()
    {
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(Guid.NewGuid().ToString())).StatusCode);
        await ExecuteAsync(connectionString, "DROP TABLE dbo.SecurityLogs");
        await RunScriptAsync("002_RF02_SecurityLogs.sql");
        await RunScriptAsync("002_RF02_SecurityLogs.sql");
        await using (var db = OpenDb())
        {
            Assert.Single(await db.Sales.ToListAsync());
            Assert.Empty(await db.Set<SecurityLog>().ToListAsync());
        }
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(Guid.NewGuid().ToString())).StatusCode);
        await using var updatedDb = OpenDb();
        Assert.Equal(2, await updatedDb.Sales.CountAsync());
        Assert.Single(await updatedDb.Set<SecurityLog>().ToListAsync());
    }

    [Fact]
    public async Task EmptyReportReturns200WithNoItems()
    {
        var report = (await client.GetFromJsonAsync<SecurityLogReport>(
            "/api/security-logs?from=2026-11-29&to=2026-11-29"))!;
        Assert.Equal(0, report.TotalCount);
        Assert.Empty(report.Items);
    }

    private Task<HttpResponseMessage> RegisterAsync(string key, string documentType = "Invoice", decimal quantity = 1)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/sales")
        {
            Content = JsonContent.Create(new RegisterSaleRequest(CustomerId, documentType,
                [new RegisterSaleItemRequest(ProductId, quantity)]))
        };
        message.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(message);
    }

    private async Task<Guid> AddLogAtAsync(DateTimeOffset at)
    {
        // Real sale/document FKs and the production write path, then controlled boundary timestamps.
        await ExecuteAsync(connectionString, $"UPDATE dbo.Products SET Stock = 100 WHERE Id = '{ProductId}'");
        var response = await RegisterAsync(Guid.NewGuid().ToString());
        response.EnsureSuccessStatusCode();
        var sale = (await response.Content.ReadFromJsonAsync<SaleResponse>())!;
        await using var db = OpenDb();
        var log = await db.Set<SecurityLog>().SingleAsync(x => x.SaleId == sale.SaleId);
        log.CreatedAtUtc = at;
        await db.SaveChangesAsync();
        return sale.SaleId;
    }

    private Comercial360DbContext OpenDb() => new(
        new DbContextOptionsBuilder<Comercial360DbContext>().UseSqlServer(connectionString).Options);

    private async Task RunScriptAsync(string file)
    {
        var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", file));
        foreach (var batch in Regex.Split(text, @"^GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(batch)) await ExecuteAsync(connectionString, batch);
    }

    private static async Task ExecuteAsync(string connection, string sql)
    {
        await using var db = new SqlConnection(connection);
        await db.OpenAsync();
        await using var command = new SqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }
}
