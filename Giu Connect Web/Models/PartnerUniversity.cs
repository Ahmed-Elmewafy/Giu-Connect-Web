using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class PartnerUniversity
{
    public int UniId { get; set; }

    public string PartnershipStatus { get; set; } = null!;

    public string ContactInfo { get; set; } = null!;

    public virtual ICollection<CooperationAgreement> CooperationAgreements { get; set; } = new List<CooperationAgreement>();

    public virtual ICollection<PartnerDepartment> PartnerDepartments { get; set; } = new List<PartnerDepartment>();

    public virtual University Uni { get; set; } = null!;
}
