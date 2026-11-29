using Comercial360.Application.Ports.Out;
using Comercial360.Application.SecurityLogs;
using Comercial360.Domain;
using Microsoft.EntityFrameworkCore;

namespace Comercial360.Adapters.Persistence;

public sealed class EfSecurityLogRepository(Comercial360DbContext db) : ISecurityLogRepository
{
    public async Task<(IReadOnlyCollection<SecurityLogResponse> Items, int TotalCount)> GetReportAsync(
        DateTimeOffset fromUtc, DateTimeOffset untilUtc, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.Set<SecurityLog>().AsNoTracking()
            .Where(x => x.CreatedAtUtc >= fromUtc && x.CreatedAtUtc < untilUtc);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new SecurityLogResponse(
                x.Id, x.SaleId, x.ElectronicDocumentId, x.EventType,
                x.Actor, x.IpAddress, x.TraceId, x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }
}
