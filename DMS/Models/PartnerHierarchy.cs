using System;
using System.Collections.Generic;

namespace DMS.Models;

public partial class PartnerHierarchy
{
    public int Id { get; set; }

    public string? Guid { get; set; }

    public string? ParentPartnerCode { get; set; }

    public string? ParentPartnerGuid { get; set; }

    public string? ChildPartnerCode { get; set; }

    public string? ChildPartnerGuid { get; set; }

    public DateTime? CreatedDate { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public string? UpdatedBy { get; set; }

    public DateTime? DeletedDate { get; set; }

    public string? DeletedBy { get; set; }

    public bool? IsActive { get; set; }
}
