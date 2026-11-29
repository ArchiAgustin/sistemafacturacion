using Comercial360.Application.SecurityLogs;

namespace Comercial360.Application.Ports.Out;

public interface ISecurityLogRepository
{
    Task<(IReadOnlyCollection<SecurityLogResponse> Items, int TotalCount)> GetReportAsync(
        DateTimeOffset fromUtc, DateTimeOffset untilUtc, int page, int pageSize,
        CancellationToken cancellationToken);
}
