using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ProgramParticipation
{
    public int PartId { get; set; }

    public string? PaymentStatus { get; set; }

    public string? VisaStatus { get; set; }

    public string? TravelStatus { get; set; }

    public virtual Participation Part { get; set; } = null!;
}
