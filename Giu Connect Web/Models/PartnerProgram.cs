using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class PartnerProgram
{
    public int PprogId { get; set; }

    public string Name { get; set; } = null!;

    public string DegreeLevel { get; set; } = null!;

    public string? Description { get; set; }

    public int PdeptId { get; set; }

    public virtual PartnerDepartment Pdept { get; set; } = null!;

    public virtual ICollection<Field> Fields { get; set; } = new List<Field>();
}
