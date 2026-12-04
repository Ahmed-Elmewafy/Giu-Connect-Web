using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class FundingOpportunity
{
    public int FundId { get; set; }

    public string Name { get; set; } = null!;

    public string Agency { get; set; } = null!;

    public string Type { get; set; } = null!;

    public decimal Amount { get; set; }

    public DateTime Deadline { get; set; }

    public string EligibilityConditions { get; set; } = null!;

    public string Status { get; set; } = null!;

    public virtual ICollection<Mobility> Parts { get; set; } = new List<Mobility>();

    public virtual ICollection<ResearchProject> Projects { get; set; } = new List<ResearchProject>();
}
