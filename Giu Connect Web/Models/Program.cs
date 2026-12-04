using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Program
{
    public int ProgramId { get; set; }

    public string Name { get; set; } = null!;

    public string DegreeLevel { get; set; } = null!;

    public int TotalCreditHours { get; set; }

    public string? Description { get; set; }

    public int DeptId { get; set; }

    public virtual ICollection<Course> Courses { get; set; } = new List<Course>();

    public virtual Department Dept { get; set; } = null!;

    public virtual ICollection<Student> Students { get; set; } = new List<Student>();

    public virtual ICollection<MobilityAgreement> Agreements { get; set; } = new List<MobilityAgreement>();

    public virtual ICollection<Field> Fields { get; set; } = new List<Field>();

    public virtual ICollection<Opportunity> Opps { get; set; } = new List<Opportunity>();
}
