using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class GeneralMoU
{
    public int AgreementId { get; set; }

    public string Intent { get; set; } = null!;

    public string CollabScope { get; set; } = null!;

    public string? RenewalTerms { get; set; }

    public virtual CooperationAgreement Agreement { get; set; } = null!;
}
