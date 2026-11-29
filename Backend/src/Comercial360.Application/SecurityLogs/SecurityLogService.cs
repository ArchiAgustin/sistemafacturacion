using Comercial360.Application.Ports.Out;

namespace Comercial360.Application.SecurityLogs;

public interface ISecurityLogService
{
    Task<SecurityLogReport> GetReportAsync(
        DateOnly from, DateOnly to, int page, CancellationToken cancellationToken);
}

public sealed class SecurityLogService(ISecurityLogRepository repository) : ISecurityLogService
{
    public const int PageSize = 50;
    public static readonly TimeSpan LimaOffset = TimeSpan.FromHours(-5);

    public async Task<SecurityLogReport> GetReportAsync(
        DateOnly from, DateOnly to, int page, CancellationToken cancellationToken)
    {
        if (from > to)
            throw new SecurityLogValidationException("La fecha inicial no puede ser posterior a la final.");
        if (to == DateOnly.MaxValue)
            throw new SecurityLogValidationException("La fecha final debe ser anterior al 31/12/9999.");
        if (page is < 1 or > 1_000_000)
            throw new SecurityLogValidationException("La página debe estar entre 1 y 1000000.");

        // Inclusive calendar dates in Peru; exclusive upper limit avoids losing subsecond events.
        var fromUtc = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), LimaOffset).ToUniversalTime();
        var untilUtc = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), LimaOffset).ToUniversalTime();
        var (items, totalCount) = await repository.GetReportAsync(
            fromUtc, untilUtc, page, PageSize, cancellationToken);
        return new SecurityLogReport(from, to, page, PageSize, totalCount, items);
    }
}
