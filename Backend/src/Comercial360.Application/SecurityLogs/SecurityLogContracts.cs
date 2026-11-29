namespace Comercial360.Application.SecurityLogs;

// Populated by the HTTP adapter, never from the sale request body.
public sealed record SecurityAuditContext(string Actor, string? IpAddress, string TraceId);

public interface ISecurityAuditContextAccessor
{
    SecurityAuditContext GetCurrent();
}

public sealed record SecurityLogResponse(
    Guid Id, Guid SaleId, Guid ElectronicDocumentId, string EventType,
    string Actor, string? IpAddress, string TraceId, DateTimeOffset CreatedAtUtc);

public sealed record SecurityLogReport(
    DateOnly From, DateOnly To, int Page, int PageSize, int TotalCount,
    IReadOnlyCollection<SecurityLogResponse> Items);

public sealed class SecurityLogValidationException(string message) : Exception(message);
