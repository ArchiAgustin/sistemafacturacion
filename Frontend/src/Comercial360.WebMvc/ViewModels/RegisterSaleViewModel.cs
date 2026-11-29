using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Comercial360.WebMvc.ViewModels;

public sealed class RegisterSaleViewModel
{
    [Required]
    public Guid? CustomerId { get; set; }

    [Required]
    public string DocumentType { get; set; } = "Invoice";

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString("N");

    public List<SaleItemViewModel> Items { get; set; } = [new(), new(), new()];
    public IReadOnlyCollection<SelectListItem> Customers { get; set; } = [];
    public IReadOnlyCollection<SelectListItem> Products { get; set; } = [];
}

public sealed class SaleItemViewModel
{
    public Guid? ProductId { get; set; }

    [Range(typeof(decimal), "0.001", "100000")]
    public decimal? Quantity { get; set; }
}
