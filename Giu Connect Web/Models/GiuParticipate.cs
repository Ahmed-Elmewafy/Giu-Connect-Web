using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class GiuParticipate
{
    public int AcademicId { get; set; }

    public int ProjectId { get; set; }

    public string? Role { get; set; }

    public virtual GiuAcademic Academic { get; set; } = null!;

    public virtual ResearchProject Project { get; set; } = null!;
}
