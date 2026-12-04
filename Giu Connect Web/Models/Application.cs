using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Application
{
    public int AppId { get; set; }

    public DateOnly AppDate { get; set; }

    public string Status { get; set; } = null!;

    public DateOnly? DecisionDate { get; set; }

    public string? Info { get; set; }

    public int StudentId { get; set; }

    public int OppId { get; set; }

    public virtual ICollection<ApplicationDocument> ApplicationDocuments { get; set; } = new List<ApplicationDocument>();

    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    public virtual Opportunity Opp { get; set; } = null!;

    public virtual Participation? Participation { get; set; }

    public virtual Student Student { get; set; } = null!;
}
