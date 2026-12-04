using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Field
{
    public int FieldId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<ResearchArea> ResearchAreas { get; set; } = new List<ResearchArea>();

    public virtual ICollection<Opportunity> Opps { get; set; } = new List<Opportunity>();

    public virtual ICollection<PartnerProgram> Pprogs { get; set; } = new List<PartnerProgram>();

    public virtual ICollection<Program> Programs { get; set; } = new List<Program>();
}
