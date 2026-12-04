using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ResearchArea
{
    public int AreaId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int FieldId { get; set; }

    public virtual Field Field { get; set; } = null!;

    public virtual ICollection<GiuAcademic> Academics { get; set; } = new List<GiuAcademic>();

    public virtual ICollection<ResearchAgreement> Agreements { get; set; } = new List<ResearchAgreement>();

    public virtual ICollection<ThesisTopic> Opps { get; set; } = new List<ThesisTopic>();

    public virtual ICollection<PartnerProfessor> PartnerProfs { get; set; } = new List<PartnerProfessor>();

    public virtual ICollection<ResearchProject> Projects { get; set; } = new List<ResearchProject>();
}
