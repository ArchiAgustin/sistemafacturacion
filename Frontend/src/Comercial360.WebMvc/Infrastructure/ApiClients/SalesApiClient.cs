using System.Net;
using System.Net.Http.Json;
using Comercial360.WebMvc.Application;
using Microsoft.AspNetCore.Mvc;

namespace Comercial360.WebMvc.Infrastructure.ApiClients;

public sealed class SalesApiClient(HttpClient http) : ISalesApiClient
{
    public async Task<IReadOnlyCollection<CustomerOption>> GetCustomersAsync(CancellationToken cancellationToken) =>
        await GetRequiredAsync<IReadOnlyCollection<CustomerOption>>("api/catalog/customers", cancellationToken);

    public async Task<IReadOnlyCollection<ProductOption>> GetProductsAsync(CancellationToken cancellationToken) =>
        await GetRequiredAsync<IReadOnlyCollection<ProductOption>>("api/catalog/products", cancellationToken);

    public async Task<(SaleResponse? Sale, string? Error)> RegisterSaleAsync(
        SaleRequest request, string idempotencyKey, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/sales")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        using var response = await http.SendAsync(message, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var sale = await response.Content.ReadFromJsonAsync<SaleResponse>(cancellationToken);
            return sale is null
                ? throw new InvalidOperationException("La API devolvió una respuesta de venta vacía.")
                : (sale, null);
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        var error = problem?.Detail ?? problem?.Title ?? $"La API respondió HTTP {(int)response.StatusCode}.";
        return (null, error);
    }

    public async Task<SaleResponse?> GetSaleAsync(Guid saleId, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"api/sales/{saleId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SaleResponse>(cancellationToken)
            ?? throw new InvalidOperationException("La API devolvió una venta vacía.");
    }

    public async Task<(SalesReportResponse? Report, string? Error)> GetSalesReportAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var uri = $"api/sales/report?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        using var response = await http.GetAsync(uri, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var report = await response.Content.ReadFromJsonAsync<SalesReportResponse>(cancellationToken);
            return report is null
                ? throw new InvalidOperationException("La API devolvió un reporte de ventas vacío.")
                : (report, null);
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        var error = problem?.Detail ?? problem?.Title ?? $"La API respondió HTTP {(int)response.StatusCode}.";
        return (null, error);
    }

    public async Task<ElectronicDocumentResponse?> GetElectronicDocumentAsync(
        Guid documentId, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"api/electronic-documents/{documentId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ElectronicDocumentResponse>(cancellationToken)
            ?? throw new InvalidOperationException("La API devolvió un estado de comprobante vacío.");
    }

    private async Task<T> GetRequiredAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new InvalidOperationException($"La API devolvió una respuesta vacía para {uri}.");
    }
}
