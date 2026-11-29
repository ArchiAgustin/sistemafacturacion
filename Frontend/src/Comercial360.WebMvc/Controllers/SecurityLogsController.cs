using Comercial360.WebMvc.Application;
using Comercial360.WebMvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Comercial360.WebMvc.Controllers;

public sealed class SecurityLogsController(
    ISecurityLogsApiClient client, ILogger<SecurityLogsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);
        var model = new SecurityLogsViewModel { From = today, To = today };
        // Retain defaults only on the first visit; blank/invalid submitted dates must show validation errors.
        await TryUpdateModelAsync(model, string.Empty, x => x.From, x => x.To, x => x.Page);
        if (ModelState.IsValid)
        {
            try
            {
                model.Report = await client.GetReportAsync(
                    model.From!.Value, model.To!.Value, model.Page, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException ||
                exception is TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "No se pudo consultar el reporte de logs de seguridad.");
                ModelState.AddModelError(string.Empty,
                    "No se pudo obtener el reporte. Verifique la API y la conexión a la base de datos.");
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            }
        }
        return View(model);
    }
}
