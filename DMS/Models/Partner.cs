using System;
using System.Collections.Generic;

namespace DMS.Models;

public partial class Partner
{
    public int Id { get; set; }

    public string? Guid { get; set; }

    public string? PartnerType { get; set; }

    public string? PartnerCode { get; set; }

    public int? PartnerMsisdn { get; set; }

    public DateTime? CreatedDate { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public string? UpdatedBy { get; set; }

    public DateTime? DeletedDate { get; set; }

    public string? DeletedBy { get; set; }

    public bool? IsActive { get; set; }
}
