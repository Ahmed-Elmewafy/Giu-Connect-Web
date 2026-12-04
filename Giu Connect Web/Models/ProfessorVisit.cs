using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ProfessorVisit
{
    public int VisitId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string Purpose { get; set; } = null!;

    public string? TravelArr { get; set; }

    public string? AccommodationArr { get; set; }

    public string Status { get; set; } = null!;

    public string? FollowUpReport { get; set; }

    public int PartnerProfId { get; set; }

    public int HostFacultyId { get; set; }

    public int CoordinatorId { get; set; }

    public int AgreementId { get; set; }

    public virtual ICollection<AgendaItem> AgendaItems { get; set; } = new List<AgendaItem>();

    public virtual CooperationAgreement Agreement { get; set; } = null!;

    public virtual GiuAcademic Coordinator { get; set; } = null!;

    public virtual Faculty HostFaculty { get; set; } = null!;

    public virtual PartnerProfessor PartnerProf { get; set; } = null!;

    public virtual ICollection<VisitOutcome> VisitOutcomes { get; set; } = new List<VisitOutcome>();
}
