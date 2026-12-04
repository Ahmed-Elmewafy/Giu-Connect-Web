using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ShortProgram
{
    public int OppId { get; set; }

    public string Duration { get; set; } = null!;

    public string Location { get; set; } = null!;

    public string HostingArrangements { get; set; } = null!;

    public int HostUniId { get; set; }

    public virtual University HostUni { get; set; } = null!;

    public virtual Opportunity Opp { get; set; } = null!;
}
