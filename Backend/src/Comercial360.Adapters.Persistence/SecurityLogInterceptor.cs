using Comercial360.Application.SecurityLogs;
using Comercial360.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Comercial360.Adapters.Persistence;

// Extend EF's write pipeline without modifying the existing sales use case or its HTTP contract.
public sealed class SecurityLogInterceptor(ISecurityAuditContextAccessor accessor) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddLogs(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddLogs(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void AddLogs(DbContext? db)
    {
        if (db is null) return;
        var sales = db.ChangeTracker.Entries<Sale>()
            .Where(x => x.State == EntityState.Added).Select(x => x.Entity).ToArray();
        if (sales.Length == 0) return;

        var context = accessor.GetCurrent();
        var pending = db.ChangeTracker.Entries<SecurityLog>()
            .Select(x => x.Entity.SaleId).ToHashSet();
        foreach (var sale in sales)
        {
            if (!pending.Add(sale.Id)) continue;
            var document = sale.ElectronicDocument
                ?? throw new InvalidOperationException("La venta requiere un comprobante para registrar su auditoría.");
            db.Set<SecurityLog>().Add(new SecurityLog
            {
                Id = Guid.NewGuid(),
                SaleId = sale.Id,
                ElectronicDocumentId = document.Id,
                Actor = string.IsNullOrWhiteSpace(context.Actor)
                    ? "Anónimo" : context.Actor[..Math.Min(context.Actor.Length, 200)],
                IpAddress = context.IpAddress,
                TraceId = context.TraceId[..Math.Min(context.TraceId.Length, 100)],
                CreatedAtUtc = sale.CreatedAtUtc
            });
        }
    }
}
