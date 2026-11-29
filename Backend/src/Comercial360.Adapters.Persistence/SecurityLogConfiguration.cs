using Comercial360.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comercial360.Adapters.Persistence;

public sealed class SecurityLogConfiguration : IEntityTypeConfiguration<SecurityLog>
{
    public void Configure(EntityTypeBuilder<SecurityLog> entity)
    {
        entity.ToTable("SecurityLogs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.EventType).HasMaxLength(50).IsRequired();
        entity.Property(x => x.Actor).HasMaxLength(200).IsRequired();
        entity.Property(x => x.IpAddress).HasMaxLength(45);
        entity.Property(x => x.TraceId).HasMaxLength(100).IsRequired();
        entity.HasIndex(x => x.SaleId).IsUnique();
        entity.HasIndex(x => x.CreatedAtUtc);
        entity.HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<ElectronicDocument>().WithMany().HasForeignKey(x => x.ElectronicDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
