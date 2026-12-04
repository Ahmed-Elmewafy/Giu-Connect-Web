using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class University
{
    public int UniId { get; set; }

    public string Name { get; set; } = null!;

    public string Country { get; set; } = null!;

    public string City { get; set; } = null!;

    public string? Description { get; set; }

    public virtual Giu? Giu { get; set; }

    public virtual ICollection<Mobility> Mobilities { get; set; } = new List<Mobility>();

    public virtual ICollection<MobilityProgram> MobilityProgramHostUnis { get; set; } = new List<MobilityProgram>();

    public virtual ICollection<MobilityProgram> MobilityProgramSendingUnis { get; set; } = new List<MobilityProgram>();

    public virtual PartnerUniversity? PartnerUniversity { get; set; }

    public virtual ICollection<ShortProgram> ShortPrograms { get; set; } = new List<ShortProgram>();
}
