namespace Comercial360.WebMvc.Application;

public sealed record SalesPageOptions(
    IReadOnlyCollection<CustomerOption> Customers,
    IReadOnlyCollection<ProductOption> Products);

public interface ISalesPageService
{
    Task<SalesPageOptions> GetCreateOptionsAsync(CancellationToken cancellationToken);
    Task<(SaleResponse? Sale, string? Error)> RegisterSaleAsync(
        SaleRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);
    Task<SaleResponse?> GetSaleAsync(Guid saleId, CancellationToken cancellationToken);
    Task<(SalesReportResponse? Report, string? Error)> GetSalesReportAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken);
}

public sealed class SalesPageService(ISalesApiClient salesApiClient) : ISalesPageService
{
    public async Task<SalesPageOptions> GetCreateOptionsAsync(CancellationToken cancellationToken)
    {
        var customersTask = salesApiClient.GetCustomersAsync(cancellationToken);
        var productsTask = salesApiClient.GetProductsAsync(cancellationToken);
        await Task.WhenAll(customersTask, productsTask);
        return new SalesPageOptions(await customersTask, await productsTask);
    }

    public Task<(SaleResponse? Sale, string? Error)> RegisterSaleAsync(
        SaleRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        salesApiClient.RegisterSaleAsync(request, idempotencyKey, cancellationToken);

    public Task<SaleResponse?> GetSaleAsync(Guid saleId, CancellationToken cancellationToken) =>
        salesApiClient.GetSaleAsync(saleId, cancellationToken);

    public Task<(SalesReportResponse? Report, string? Error)> GetSalesReportAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken) =>
        salesApiClient.GetSalesReportAsync(from, to, cancellationToken);
}
