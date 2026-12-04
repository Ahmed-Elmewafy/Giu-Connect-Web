using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Course
{
    public int CourseId { get; set; }

    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;

    public int CreditHours { get; set; }

    public int Level { get; set; }

    public int ProgramId { get; set; }

    public virtual ICollection<CourseEquivalency> CourseEquivalencies { get; set; } = new List<CourseEquivalency>();

    public virtual Program Program { get; set; } = null!;

    public virtual ICollection<Course> Courses { get; set; } = new List<Course>();

    public virtual ICollection<Opportunity> Opps { get; set; } = new List<Opportunity>();

    public virtual ICollection<Course> PrereqCourses { get; set; } = new List<Course>();

    public virtual ICollection<Student> Students { get; set; } = new List<Student>();
}
