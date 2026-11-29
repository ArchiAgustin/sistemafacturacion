namespace Comercial360.Domain;

public sealed class SecurityLog
{
    public Guid Id { get; set; }
    public Guid SaleId { get; set; }
    public Guid ElectronicDocumentId { get; set; }
    public string EventType { get; set; } = "SaleRegistered";
    public string Actor { get; set; } = "Anónimo";
    public string? IpAddress { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
}
