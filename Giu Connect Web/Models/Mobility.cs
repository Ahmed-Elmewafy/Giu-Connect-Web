using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Mobility
{
    public int PartId { get; set; }

    public string? PreTravelStatus { get; set; }

    public string? DuringStatus { get; set; }

    public string? PostStatus { get; set; }

    public string? FinalOutcome { get; set; }

    public int HostUniId { get; set; }

    public virtual ICollection<CourseEquivalency> CourseEquivalencies { get; set; } = new List<CourseEquivalency>();

    public virtual University HostUni { get; set; } = null!;

    public virtual Participation Part { get; set; } = null!;

    public virtual ICollection<FundingOpportunity> Funds { get; set; } = new List<FundingOpportunity>();
}
