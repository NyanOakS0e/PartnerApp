namespace DMS.Features.Partners;

public sealed record PartnerResponse(
    int Id,
    string? Guid,
    string? PartnerType,
    string? PartnerCode,
    int? PartnerMsisdn,
    DateTime? CreatedDate,
    string? CreatedBy,
    bool? IsActive);
