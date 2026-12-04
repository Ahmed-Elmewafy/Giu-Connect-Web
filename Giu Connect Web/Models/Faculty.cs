using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Faculty
{
    public int FacultyId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Department> Departments { get; set; } = new List<Department>();

    public virtual ICollection<ProfessorVisit> ProfessorVisits { get; set; } = new List<ProfessorVisit>();
}
