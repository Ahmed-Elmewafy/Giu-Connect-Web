using Giu_Connect_Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Giu_Connect_Web.Services;

// Read-only lists used to fill the drop-down lists in forms, so users pick existing records
// instead of typing IDs. All changes still go through the Milestone 2 procedures.
public class Lookups
{
    private readonly GiuConnectContext _db;

    public Lookups(GiuConnectContext db)
    {
        _db = db;
    }

    public Task<List<LookupItem>> Faculties() => _db.Faculties.AsNoTracking().OrderBy(f => f.Name)
        .Select(f => new LookupItem(f.FacultyId, f.Name)).ToListAsync();

    public Task<List<LookupItem>> Fields() => _db.Fields.AsNoTracking().OrderBy(f => f.Name)
        .Select(f => new LookupItem(f.FieldId, f.Name)).ToListAsync();

    public Task<List<LookupItem>> ResearchAreas() => _db.ResearchAreas.AsNoTracking().OrderBy(a => a.Name)
        .Select(a => new LookupItem(a.AreaId, a.Name)).ToListAsync();

    public Task<List<LookupItem>> Programs() => _db.Programs.AsNoTracking().OrderBy(p => p.Name)
        .Select(p => new LookupItem(p.ProgramId, p.Name + " (" + p.DegreeLevel + ")")).ToListAsync();

    public Task<List<LookupItem>> Courses() => _db.Courses.AsNoTracking().OrderBy(c => c.Code)
        .Select(c => new LookupItem(c.CourseId, c.Code + " - " + c.Title)).ToListAsync();

    public Task<List<LookupItem>> Skills() => _db.Skills.AsNoTracking().OrderBy(s => s.Name)
        .Select(s => new LookupItem(s.SkillId, s.Name)).ToListAsync();

    public Task<List<LookupItem>> PartnerUniversities() => _db.PartnerUniversities.AsNoTracking().OrderBy(p => p.Uni.Name)
        .Select(p => new LookupItem(p.UniId, p.Uni.Name + " (" + p.Uni.Country + ")")).ToListAsync();

    public Task<List<LookupItem>> Universities() => _db.Universities.AsNoTracking().OrderBy(u => u.Name)
        .Select(u => new LookupItem(u.UniId, u.Name + " (" + u.Country + ")")).ToListAsync();

    public Task<List<LookupItem>> PartnerDepartments() => _db.PartnerDepartments.AsNoTracking()
        .OrderBy(d => d.PartnerUni.Uni.Name).ThenBy(d => d.Name)
        .Select(d => new LookupItem(d.PdeptId, d.Name + " - " + d.PartnerUni.Uni.Name)).ToListAsync();

    public Task<List<LookupItem>> Agreements() => _db.CooperationAgreements.AsNoTracking().OrderBy(a => a.Title)
        .Select(a => new LookupItem(a.AgreementId, "#" + a.AgreementId + " " + a.Title + " (" + a.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> MobilityAgreements() => _db.MobilityAgreements.AsNoTracking().OrderBy(m => m.Agreement.Title)
        .Select(m => new LookupItem(m.AgreementId, "#" + m.AgreementId + " " + m.Agreement.Title + " (" + m.Agreement.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> ResearchAgreements() => _db.ResearchAgreements.AsNoTracking().OrderBy(r => r.Agreement.Title)
        .Select(r => new LookupItem(r.AgreementId, "#" + r.AgreementId + " " + r.Agreement.Title + " (" + r.Agreement.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> Opportunities(string? type = null, bool openOnly = false) => _db.Opportunities.AsNoTracking()
        .Where(o => (type == null || o.Type == type) && (!openOnly || o.Status == "Open"))
        .OrderBy(o => o.Title)
        .Select(o => new LookupItem(o.OppId, "#" + o.OppId + " " + o.Title + " (" + o.Type + ", " + o.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> FundingOpportunities(string? type = null) => _db.FundingOpportunities.AsNoTracking()
        .Where(f => type == null || f.Type == type)
        .OrderBy(f => f.Name)
        .Select(f => new LookupItem(f.FundId, f.Name + " (" + f.Type + ", " + f.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> GiuAcademics() => _db.GiuAcademics.AsNoTracking().OrderBy(a => a.Person.FullName)
        .Select(a => new LookupItem(a.PersonId, a.Person.FullName + " (" + a.AcademicRank + ")")).ToListAsync();

    public Task<List<LookupItem>> ProfessorVisits() => _db.ProfessorVisits.AsNoTracking().OrderByDescending(v => v.StartDate)
        .Select(v => new LookupItem(v.VisitId, "#" + v.VisitId + " " + v.PartnerProf.Person.FullName + ": " + v.Purpose + " (" + v.Status + ")")).ToListAsync();

    // Mobilities, named by student and program, for the Program Coordinator's participation forms.
    public Task<List<LookupItem>> Mobilities() => _db.Mobilities.AsNoTracking().OrderByDescending(m => m.PartId)
        .Select(m => new LookupItem(m.PartId, "#" + m.PartId + " " + m.Part.App.Student.Person.FullName + " - " + m.Part.App.Opp.Title + " (" + m.Part.Status + ")")).ToListAsync();

    public Task<List<LookupItem>> ProgramParticipations() => _db.ProgramParticipations.AsNoTracking().OrderByDescending(p => p.PartId)
        .Select(p => new LookupItem(p.PartId, "#" + p.PartId + " " + p.Part.App.Student.Person.FullName + " - " + p.Part.App.Opp.Title + " (" + p.Part.Status + ")")).ToListAsync();
}
