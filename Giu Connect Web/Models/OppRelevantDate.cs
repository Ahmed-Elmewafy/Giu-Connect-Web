using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class OppRelevantDate
{
    public int OppId { get; set; }

    public DateOnly RelevantDate { get; set; }

    public virtual Opportunity Opp { get; set; } = null!;
}
