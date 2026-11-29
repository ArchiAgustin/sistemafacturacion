using Comercial360.Application.SecurityLogs;
using Microsoft.AspNetCore.Mvc;

namespace Comercial360.Api.Adapters.In.Http;

[ApiController]
[Route("api/security-logs")]
public sealed class SecurityLogsController(ISecurityLogService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(SecurityLogReport), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SecurityLogReport>> GetReport(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken cancellationToken, [FromQuery] int page = 1)
    {
        if (from is null || to is null)
            return Problem(statusCode: 400, title: "Fechas requeridas",
                detail: "Indique from y to con formato yyyy-MM-dd (fechas de Perú, UTC-5).");
        try
        {
            return Ok(await service.GetReportAsync(from.Value, to.Value, page, cancellationToken));
        }
        catch (SecurityLogValidationException exception)
        {
            return Problem(statusCode: 400, title: "Filtro inválido", detail: exception.Message);
        }
    }
}
