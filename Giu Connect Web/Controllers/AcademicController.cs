using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // GIU Academic - Research interests, collaborators, and the thesis topics they supervise.
    public class AcademicController : PortalController
    {
        private const string Role = "GIUAcademic";

        public AcademicController(GiuConnectContext context) : base(context)
        {
        }

        // DeclareResearchInterest, RemoveResearchInterest and FindPartnerCollaborators(@academic_id)
        public async Task<IActionResult> Interests()
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var myAreas = await _context.GiuAcademics.AsNoTracking()
                .Where(a => a.PersonId == me)
                .SelectMany(a => a.Areas)
                .OrderBy(a => a.Name)
                .Select(a => new LookupItem(a.AreaId, a.Name)).ToListAsync();
            var allAreas = await Lists.ResearchAreas();
            var newAreas = allAreas.Where(a => myAreas.All(m => m.Id != a.Id)).ToList();

            var (collaborators, error) = await TryQueryAsync(
                "SELECT * FROM dbo.FindPartnerCollaborators(@me) ORDER BY Shared_Research_Areas DESC",
                "Could not find collaborators", new SqlParameter("@me", me));

            return View("ActionPage", new ActionPage
            {
                Title = "Research Interests & Collaborators",
                Intro = "Declare the research areas you work in. Partner professors who share them are listed as possible collaborators.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "declare", Button = "Declare interest", Action = "DeclareInterest", Submit = "Declare interest",
                        Unavailable = newAreas.Count == 0 ? "You have already declared every research area." : null,
                        Fields = { FormField.Select("areaId", "Research area", newAreas) }
                    },
                    new ActionForm
                    {
                        Id = "remove", Button = "Remove interest", Action = "RemoveInterest", Submit = "Remove interest", Danger = true,
                        Confirm = "Remove this research interest?",
                        Unavailable = myAreas.Count == 0 ? "You have not declared any research interests yet." : null,
                        Fields = { FormField.Select("areaId", "Research area", myAreas) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "areas", Title = "My research interests",
                        Facts = { ("Declared areas", myAreas.Count == 0 ? "None yet" : string.Join(", ", myAreas.Select(a => a.Name))) }
                    },
                    new ReportSection
                    {
                        Id = "collaborators", Title = "Possible partner collaborators",
                        Table = collaborators, Error = error,
                        EmptyMessage = "No partner professors share your research interests yet."
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeclareInterest(int areaId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("DeclareResearchInterest", "Failed to declare interest", "Research interest declared.", ("academic_id", CurrentPersonId), ("area_id", areaId));
            return RedirectToAction("Interests");
        }

        [HttpPost]
        public async Task<IActionResult> RemoveInterest(int areaId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("RemoveResearchInterest", "Failed to remove interest", "Research interest removed.", ("academic_id", CurrentPersonId), ("area_id", areaId));
            return RedirectToAction("Interests");
        }

        // ViewSupervisedTopics(@supervisor_id); for a chosen topic FindCoSupervisors(@opp_id),
        // ViewTopicApplicants(@opp_id) and CheckEligibility(@student_id, @opp_id); EvaluateInterview.
        public async Task<IActionResult> Topics(int? oppId, int? studentId)
        {
            if (Deny(Role) is { } denied) return denied;
            int me = CurrentPersonId!.Value;

            var (supervised, supervisedError) = await TryQueryAsync("SELECT * FROM dbo.ViewSupervisedTopics(@me)",
                "Could not load your topics", new SqlParameter("@me", me));

            var topics = await _context.ThesisTopics.AsNoTracking()
                .Where(t => t.SupervisorId == me)
                .OrderBy(t => t.Opp.Title)
                .Select(t => new LookupItem(t.OppId, "#" + t.OppId + " " + t.Opp.Title + " (" + t.Opp.Status + ")")).ToListAsync();
            if (oppId.HasValue && topics.All(t => t.Id != oppId)) oppId = null;
            string? noTopics = topics.Count == 0 ? "You do not supervise any thesis topics yet." : null;

            DataTable? coSupervisors = null, applicants = null;
            string? coError = null, applicantsError = null;
            var applicantChoices = new List<LookupItem>();
            var facts = new List<(string, string)>();
            if (oppId.HasValue)
            {
                (coSupervisors, coError) = await TryQueryAsync("SELECT * FROM dbo.FindCoSupervisors(@opp)",
                    "Could not find co-supervisors", new SqlParameter("@opp", oppId.Value));
                (applicants, applicantsError) = await TryQueryAsync("SELECT * FROM dbo.ViewTopicApplicants(@opp)",
                    "Could not load the applicants", new SqlParameter("@opp", oppId.Value));
                applicantChoices = await _context.Applications.AsNoTracking()
                    .Where(a => a.OppId == oppId)
                    .OrderBy(a => a.Student.Person.FullName)
                    .Select(a => new LookupItem(a.StudentId, a.Student.Person.FullName + " (" + a.Status + ")")).ToListAsync();

                if (studentId.HasValue && applicantChoices.Any(a => a.Id == studentId))
                {
                    var (eligible, eligibleError) = await TryScalarAsync("SELECT dbo.CheckEligibility(@s, @opp)",
                        "Could not check eligibility", new SqlParameter("@s", studentId.Value), new SqlParameter("@opp", oppId.Value));
                    var name = applicantChoices.First(a => a.Id == studentId).Name;
                    facts.Add((name, eligibleError ?? (eligible is true ? "Eligible" : "Not eligible")));
                }
            }

            // Interviews of applicants to the topics this academic supervises
            var interviews = await _context.Interviews.AsNoTracking()
                .Where(i => i.App.Opp.ThesisTopic != null && i.App.Opp.ThesisTopic.SupervisorId == me)
                .OrderByDescending(i => i.Date)
                .Select(i => new { i.InterviewId, i.Date, i.Outcome, Student = i.App.Student.Person.FullName, i.App.Opp.Title })
                .ToListAsync();
            var interviewChoices = interviews
                .Select(i => new LookupItem(i.InterviewId, $"#{i.InterviewId} {i.Student} - {i.Title} ({i.Date:dd MMM yyyy}{(i.Outcome == null ? "" : ", " + i.Outcome)})"))
                .ToList();

            var topicPicker = FormField.Select("oppId", "Thesis topic", topics, oppId);
            return View("ActionPage", new ActionPage
            {
                Title = "My Thesis Topics",
                Intro = "Follow the thesis topics you supervise, find partner professors to co-supervise them, review applicants and evaluate interviews.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "evaluate", Button = "Evaluate interview", Action = "EvaluateInterview", Submit = "Save evaluation",
                        Unavailable = interviewChoices.Count == 0 ? "There are no interviews for your thesis topics yet." : null,
                        Fields =
                        {
                            FormField.Select("interviewId", "Interview", interviewChoices),
                            new("outcome", "Outcome") { MaxLength = 50, Placeholder = "Example: Passed" },
                            new("notes", "Notes", "textarea", false) { MaxLength = 500 }
                        }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "supervised", Title = "Topics I supervise", Table = supervised, Error = supervisedError,
                        EmptyMessage = "You do not supervise any thesis topics yet."
                    },
                    new ReportSection
                    {
                        Id = "cosupervisors", Title = "Possible co-supervisors",
                        Description = "Partner professors whose research interests match the topic's research areas.",
                        Unavailable = noTopics, Fields = { topicPicker }, Shown = oppId.HasValue,
                        Table = coSupervisors, Error = coError, EmptyMessage = "No partner professor shares this topic's research areas."
                    },
                    new ReportSection
                    {
                        Id = "applicants", Title = "Applicants", Unavailable = noTopics, Fields = { topicPicker }, Shown = oppId.HasValue,
                        Table = applicants, Error = applicantsError, EmptyMessage = "No students have applied to this topic yet."
                    },
                    new ReportSection
                    {
                        Id = "eligibility", Title = "Check an applicant's eligibility",
                        Description = "Eligible means the student's program is allowed and they have every required course and skill.",
                        Unavailable = noTopics ?? (oppId == null ? "Choose a thesis topic above first." : applicantChoices.Count == 0 ? "This topic has no applicants yet." : null),
                        Fields = { FormField.Select("studentId", "Applicant", applicantChoices, studentId) },
                        Keep = { ["oppId"] = oppId?.ToString() },
                        Submit = "Check", Shown = facts.Count > 0, Facts = facts
                    }
                }
            });
        }

        // EvaluateInterview(@interview_id, @outcome, @notes)
        [HttpPost]
        public async Task<IActionResult> EvaluateInterview(int interviewId, string outcome, string? notes)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(outcome) == null) Fail("Failed to evaluate interview: Enter the outcome.");
            else await RunAsync("EvaluateInterview", "Failed to evaluate interview", "Interview evaluated.",
                ("interview_id", interviewId), ("outcome", outcome.Trim()), ("notes", Clean(notes)));
            return RedirectToAction("Topics");
        }
    }
}
