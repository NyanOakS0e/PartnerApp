using System;
using System.Collections.Generic;

namespace Erefill.Models;

public partial class PartnerMpin
{
    public int Id { get; set; }

    public string? Guid { get; set; }

    public int? PartnerMsisdn { get; set; }

    public string? Mpin { get; set; }

    public DateTime? CreatedDate { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public string? UpdatedBy { get; set; }

    public string? DeletedDate { get; set; }

    public bool? IsActive { get; set; }
}
