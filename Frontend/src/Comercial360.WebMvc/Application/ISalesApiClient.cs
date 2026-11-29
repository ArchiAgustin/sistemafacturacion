namespace Comercial360.WebMvc.Application;

public interface ISalesApiClient
{
    Task<IReadOnlyCollection<CustomerOption>> GetCustomersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ProductOption>> GetProductsAsync(CancellationToken cancellationToken);
    Task<(SaleResponse? Sale, string? Error)> RegisterSaleAsync(
        SaleRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);
    Task<SaleResponse?> GetSaleAsync(Guid saleId, CancellationToken cancellationToken);
    Task<(SalesReportResponse? Report, string? Error)> GetSalesReportAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken);
    Task<ElectronicDocumentResponse?> GetElectronicDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken);
}
