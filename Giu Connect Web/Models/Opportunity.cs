using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Opportunity
{
    public int OppId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string Type { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateOnly AppOpenDate { get; set; }

    public DateOnly AppCloseDate { get; set; }

    public int Capacity { get; set; }

    public string LocationMode { get; set; } = null!;

    public int? AgreementId { get; set; }

    public int? OfferedByRepId { get; set; }

    public virtual CooperationAgreement? Agreement { get; set; }

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual MobilityProgram? MobilityProgram { get; set; }

    public virtual CompanyRep? OfferedByRep { get; set; }

    public virtual ICollection<OppLanguageReq> OppLanguageReqs { get; set; } = new List<OppLanguageReq>();

    public virtual ICollection<OppRelevantDate> OppRelevantDates { get; set; } = new List<OppRelevantDate>();

    public virtual ShortProgram? ShortProgram { get; set; }

    public virtual ThesisTopic? ThesisTopic { get; set; }

    public virtual ICollection<Course> Courses { get; set; } = new List<Course>();

    public virtual ICollection<Field> Fields { get; set; } = new List<Field>();

    public virtual ICollection<Program> Programs { get; set; } = new List<Program>();

    public virtual ICollection<Skill> Skills { get; set; } = new List<Skill>();
}
