using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class MobilityAgreement
{
    public int AgreementId { get; set; }

    public string ExchangeTerms { get; set; } = null!;

    public string DoubleDegreeTerms { get; set; } = null!;

    public int SeatQuota { get; set; }

    public string TuitionArrangement { get; set; } = null!;

    public virtual CooperationAgreement Agreement { get; set; } = null!;

    public virtual ICollection<MobAgrSemester> MobAgrSemesters { get; set; } = new List<MobAgrSemester>();

    public virtual ICollection<Program> Programs { get; set; } = new List<Program>();
}
