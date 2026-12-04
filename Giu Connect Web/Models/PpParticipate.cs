using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class PpParticipate
{
    public int PartnerProfId { get; set; }

    public int ProjectId { get; set; }

    public string? Role { get; set; }

    public virtual PartnerProfessor PartnerProf { get; set; } = null!;

    public virtual ResearchProject Project { get; set; } = null!;
}
