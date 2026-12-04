using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Interviewer
{
    public int InterviewerId { get; set; }

    public string Role { get; set; } = null!;

    public int PersonId { get; set; }

    public virtual Person Person { get; set; } = null!;

    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();
}
