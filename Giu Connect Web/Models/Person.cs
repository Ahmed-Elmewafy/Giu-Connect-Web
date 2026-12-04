using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Person
{
    public int PersonId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string AccountStatus { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string? ProfilePicture { get; set; }

    public virtual CompanyRep? CompanyRep { get; set; }

    public virtual GiuAcademic? GiuAcademic { get; set; }

    public virtual Interviewer? Interviewer { get; set; }

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual PartnerProfessor? PartnerProfessor { get; set; }

    public virtual Student? Student { get; set; }

    public virtual TopicProvider? TopicProvider { get; set; }
}
