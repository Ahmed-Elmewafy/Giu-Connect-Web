using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ResearchOutput
{
    public int OutputId { get; set; }

    public string Type { get; set; } = null!;

    public string Title { get; set; } = null!;

    public DateOnly Date { get; set; }

    public string? Reference { get; set; }

    public string Status { get; set; } = null!;

    public int ProjectId { get; set; }

    public virtual ResearchProject Project { get; set; } = null!;
}
