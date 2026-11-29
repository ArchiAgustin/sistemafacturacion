using System.ComponentModel.DataAnnotations;
using Comercial360.WebMvc.Application;

namespace Comercial360.WebMvc.ViewModels;

public sealed class SecurityLogsViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Indique la fecha inicial.")]
    [Display(Name = "Desde")]
    [DataType(DataType.Date)]
    public DateOnly? From { get; set; }

    [Required(ErrorMessage = "Indique la fecha final.")]
    [Display(Name = "Hasta")]
    [DataType(DataType.Date)]
    public DateOnly? To { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "El número de página no es válido.")]
    public int Page { get; set; } = 1;
    public SecurityLogReport? Report { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From.HasValue && To.HasValue && From > To)
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(To)]);
        if (To == DateOnly.MaxValue)
            yield return new ValidationResult("La fecha final debe ser anterior al 31/12/9999.", [nameof(To)]);
    }
}
