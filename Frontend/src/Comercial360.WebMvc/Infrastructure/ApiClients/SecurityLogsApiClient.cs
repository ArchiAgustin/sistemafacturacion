using System.Globalization;
using System.Net.Http.Json;
using Comercial360.WebMvc.Application;

namespace Comercial360.WebMvc.Infrastructure.ApiClients;

public sealed class SecurityLogsApiClient(HttpClient http) : ISecurityLogsApiClient
{
    public async Task<SecurityLogReport> GetReportAsync(
        DateOnly from, DateOnly to, int page, CancellationToken cancellationToken)
    {
        var uri = string.Create(CultureInfo.InvariantCulture,
            $"api/security-logs?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}");
        using var response = await http.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SecurityLogReport>(cancellationToken)
            ?? throw new InvalidOperationException("La API devolvió un reporte vacío.");
    }
}
