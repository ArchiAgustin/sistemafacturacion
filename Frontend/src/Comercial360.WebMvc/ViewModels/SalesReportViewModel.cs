using System.ComponentModel.DataAnnotations;
using Comercial360.WebMvc.Application;

namespace Comercial360.WebMvc.ViewModels;

public sealed class SalesReportViewModel
{
    [Display(Name = "Fecha inicial")]
    [DataType(DataType.Date)]
    public DateOnly? From { get; set; }

    [Display(Name = "Fecha final")]
    [DataType(DataType.Date)]
    public DateOnly? To { get; set; }

    public SalesReportResponse? Report { get; set; }
}
