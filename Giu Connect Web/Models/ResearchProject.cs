using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ResearchProject
{
    public int ProjectId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public int? ResAgreementId { get; set; }

    public virtual ICollection<GiuParticipate> GiuParticipates { get; set; } = new List<GiuParticipate>();

    public virtual ICollection<PpParticipate> PpParticipates { get; set; } = new List<PpParticipate>();

    public virtual ICollection<ProjectDeadline> ProjectDeadlines { get; set; } = new List<ProjectDeadline>();

    public virtual ResearchAgreement? ResAgreement { get; set; }

    public virtual ICollection<ResearchOutput> ResearchOutputs { get; set; } = new List<ResearchOutput>();

    public virtual ICollection<ResearchArea> Areas { get; set; } = new List<ResearchArea>();

    public virtual ICollection<FundingOpportunity> Funds { get; set; } = new List<FundingOpportunity>();
}
