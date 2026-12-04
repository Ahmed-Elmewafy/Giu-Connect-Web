using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Interview
{
    public int InterviewId { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly Time { get; set; }

    public string LocationMode { get; set; } = null!;

    public string? Outcome { get; set; }

    public string? Notes { get; set; }

    public int AppId { get; set; }

    public virtual Application App { get; set; } = null!;

    public virtual ICollection<Interviewer> Interviewers { get; set; } = new List<Interviewer>();
}
