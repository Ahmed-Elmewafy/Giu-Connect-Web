using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class CompanyRep
{
    public int PersonId { get; set; }

    public string CompanyName { get; set; } = null!;

    public string Sector { get; set; } = null!;

    public string Position { get; set; } = null!;

    public string Location { get; set; } = null!;

    public virtual ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();

    public virtual Person Person { get; set; } = null!;
}
