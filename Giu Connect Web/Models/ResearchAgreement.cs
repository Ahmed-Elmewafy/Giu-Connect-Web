using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ResearchAgreement
{
    public int AgreementId { get; set; }

    public string? IpTerms { get; set; }

    public string? FundingFramework { get; set; }

    public virtual CooperationAgreement Agreement { get; set; } = null!;

    public virtual ICollection<ResearchProject> ResearchProjects { get; set; } = new List<ResearchProject>();

    public virtual ICollection<ResearchArea> Areas { get; set; } = new List<ResearchArea>();
}
