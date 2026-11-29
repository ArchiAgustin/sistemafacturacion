using Comercial360.WebMvc.Application;
using Comercial360.WebMvc.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Comercial360.WebMvc.Controllers;

public sealed class SalesController(ISalesPageService salesPageService, ILogger<SalesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new RegisterSaleViewModel();
        await PopulateOptionsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RegisterSaleViewModel model, CancellationToken cancellationToken)
    {
        var selectedItems = model.Items
            .Where(x => x.ProductId.HasValue && x.ProductId != Guid.Empty)
            .ToArray();
        if (selectedItems.Length == 0)
            ModelState.AddModelError(nameof(model.Items), "Agregue al menos un producto.");
        if (selectedItems.Any(x => !x.Quantity.HasValue || x.Quantity <= 0))
            ModelState.AddModelError(nameof(model.Items), "La cantidad de cada producto debe ser mayor que cero.");

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model, cancellationToken);
            return View(model);
        }

        var request = new SaleRequest(
            model.CustomerId!.Value,
            model.DocumentType,
            selectedItems.Select(x => new SaleItemRequest(x.ProductId!.Value, x.Quantity!.Value)).ToArray());

        (SaleResponse? Sale, string? Error) result;
        try
        {
            result = await salesPageService.RegisterSaleAsync(request, model.IdempotencyKey, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No se pudo registrar la venta en el backend.");
            ModelState.AddModelError(string.Empty, "No se pudo conectar con el backend. La venta no fue confirmada.");
            await PopulateOptionsAsync(model, cancellationToken);
            return View(model);
        }

        var (sale, error) = result;
        if (sale is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "No se pudo registrar la venta.");
            await PopulateOptionsAsync(model, cancellationToken);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = sale.SaleId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var sale = await salesPageService.GetSaleAsync(id, cancellationToken);
            return sale is null ? NotFound() : View(sale);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No se pudo consultar la venta {SaleId} en el backend.", id);
            return ServiceUnavailable();
        }
    }

    private async Task PopulateOptionsAsync(RegisterSaleViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var options = await salesPageService.GetCreateOptionsAsync(cancellationToken);
            model.Customers = options.Customers
                .Select(x => new SelectListItem($"{x.Name} ({x.DocumentNumber})", x.Id.ToString()))
                .ToArray();
            model.Products = options.Products
                .Select(x => new SelectListItem($"{x.Code} — {x.Description} | stock {x.Stock}", x.Id.ToString()))
                .ToArray();
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No se pudo cargar el catálogo desde el backend.");
            ModelState.AddModelError(string.Empty, "No se pudo conectar con el backend. Verifique que la API esté ejecutándose.");
            model.Customers = [];
            model.Products = [];
        }
    }

    private IActionResult ServiceUnavailable() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, "No se pudo conectar con el backend. Verifique que la API esté ejecutándose.");
}
