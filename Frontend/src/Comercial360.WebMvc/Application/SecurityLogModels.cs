namespace Comercial360.WebMvc.Application;

public sealed record SecurityLogResponse(
    Guid Id, Guid SaleId, Guid ElectronicDocumentId, string EventType,
    string Actor, string? IpAddress, string TraceId, DateTimeOffset CreatedAtUtc);

public sealed record SecurityLogReport(
    DateOnly From, DateOnly To, int Page, int PageSize, int TotalCount,
    IReadOnlyCollection<SecurityLogResponse> Items);

public interface ISecurityLogsApiClient
{
    Task<SecurityLogReport> GetReportAsync(
        DateOnly from, DateOnly to, int page, CancellationToken cancellationToken);
}
