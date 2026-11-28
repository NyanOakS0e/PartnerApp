using System.ComponentModel.DataAnnotations;

namespace DMS.Features.Partners;

public sealed class CreatePartnerRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    [RegularExpression(@"^\s*\p{L}", ErrorMessage = "Partner type must begin with a letter.")]
    public string? PartnerType { get; init; }

    [Range(1, int.MaxValue)]
    public int PartnerMsisdn { get; init; }
}
