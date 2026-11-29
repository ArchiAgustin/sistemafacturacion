using Comercial360.Application.SecurityLogs;

namespace Comercial360.Api.Adapters.In.Http;

public sealed class HttpSecurityAuditContextAccessor(IHttpContextAccessor accessor) : ISecurityAuditContextAccessor
{
    public SecurityAuditContext GetCurrent()
    {
        var context = accessor.HttpContext;
        return new SecurityAuditContext(
            context?.User.Identity?.IsAuthenticated == true
                ? context.User.Identity.Name ?? "Usuario autenticado"
                : "Anónimo",
            context?.Connection.RemoteIpAddress?.ToString(),
            context?.TraceIdentifier ?? string.Empty);
    }
}
