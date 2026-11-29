namespace Comercial360.WebMvc.Application;

public sealed record CustomerOption(Guid Id, string Name, string DocumentNumber);
public sealed record ProductOption(
    Guid Id,
    string Code,
    string Description,
    decimal UnitNetPrice,
    decimal TaxRate,
    decimal Stock);
public sealed record SaleItemRequest(Guid ProductId, decimal Quantity);
public sealed record SaleRequest(
    Guid CustomerId,
    string DocumentType,
    IReadOnlyCollection<SaleItemRequest> Items);
public sealed record SaleLineResponse(
    Guid ProductId,
    string Description,
    decimal Quantity,
    decimal UnitNetPrice,
    decimal TaxRate,
    decimal NetAmount,
    decimal TaxAmount,
    decimal Total);
public sealed record SaleResponse(
    Guid SaleId,
    Guid CustomerId,
    string CustomerName,
    string DocumentType,
    string SaleStatus,
    decimal Subtotal,
    decimal TaxTotal,
    decimal Total,
    DateTimeOffset CreatedAtUtc,
    Guid ElectronicDocumentId,
    string ElectronicDocumentStatus,
    IReadOnlyCollection<SaleLineResponse> Items);
public sealed record SalesReportItemResponse(
    Guid SaleId,
    DateTimeOffset CreatedAtUtc,
    string CustomerName,
    string CustomerDocumentNumber,
    string DocumentType,
    string SaleStatus,
    decimal Subtotal,
    decimal TaxTotal,
    decimal Total);
public sealed record SalesReportResponse(
    DateOnly From,
    DateOnly To,
    int SalesCount,
    decimal Subtotal,
    decimal TaxTotal,
    decimal Total,
    IReadOnlyCollection<SalesReportItemResponse> Sales);
public sealed record ElectronicDocumentResponse(
    Guid Id,
    Guid SaleId,
    string DocumentType,
    string Status,
    string? ExternalReference,
    DateTimeOffset CreatedAtUtc);
