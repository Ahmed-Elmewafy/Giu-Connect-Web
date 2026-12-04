using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class CourseEquivalency
{
    public int PartId { get; set; }

    public string HostCourseTitle { get; set; } = null!;

    public decimal HostCredits { get; set; }

    public decimal TransferredCredits { get; set; }

    public string ApprovalStatus { get; set; } = null!;

    public int GiuCourseId { get; set; }

    public virtual Course GiuCourse { get; set; } = null!;

    public virtual Mobility Part { get; set; } = null!;
}
