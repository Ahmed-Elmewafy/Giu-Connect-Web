using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 1 - Student Profiles, Component 3 - Student Applications,
    // Component 4 - Students' interviews and participations.
    public class StudentController : PortalController
    {
        public static readonly string[] OpportunityTypes = { "Thesis Topic", "Short Program", "Mobility Program" };

        public StudentController(GiuConnectContext context) : base(context)
        {
        }

        // C1 Student Profiles (a): ViewMyProfile(@person_id)
        public async Task<IActionResult> Profile()
        {
            if (Deny("Student") is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyProfile(@id)", "Could not load your profile",
                new SqlParameter("@id", CurrentPersonId!.Value));
            ViewBag.Profile = table;
            ViewBag.Error = error;

            var student = await _context.Students.AsNoTracking().FirstOrDefaultAsync(s => s.PersonId == CurrentPersonId);
            ViewBag.Student = student;
            ViewBag.Courses = await _context.Courses.AsNoTracking().OrderBy(c => c.Code).ToListAsync();
            ViewBag.Skills = await _context.Skills.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
            return View();
        }

        // C1 Student Profiles (b): UpdateStudentProfile(@person_id, @current_semester, @language_level, @cv)
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(int currentSemester, string languageLevel, string cv)
        {
            if (Deny("Student") is { } denied) return denied;

            if (currentSemester <= 0 || string.IsNullOrWhiteSpace(languageLevel) || string.IsNullOrWhiteSpace(cv))
            {
                Fail("Failed to update profile: Current semester must be greater than 0, and language level and CV cannot be empty.");
                return RedirectToAction("Profile");
            }

            if (await CallProcedureAsync("UpdateStudentProfile", "Failed to update profile",
                    ("person_id", CurrentPersonId), ("current_semester", currentSemester), ("language_level", languageLevel.Trim()), ("cv", cv.Trim())) is (true, var message))
            {
                Succeed("Your profile was updated.", message);
            }
            return RedirectToAction("Profile");
        }

        // C1 Student Profiles (c): AddCompletedCourse(@student_id, @course_id)
        [HttpPost]
        public async Task<IActionResult> AddCompletedCourse(int courseId)
        {
            if (Deny("Student") is { } denied) return denied;

            if (await CallProcedureAsync("AddCompletedCourse", "Failed to record the course",
                    ("student_id", CurrentPersonId), ("course_id", courseId)) is (true, var message))
            {
                Succeed("Course recorded as completed.", message);
            }
            return RedirectToAction("Profile");
        }

        // C1 Student Profiles (d): AddMySkill(@student_id, @skill_id)
        [HttpPost]
        public async Task<IActionResult> AddSkill(int skillId)
        {
            if (Deny("Student") is { } denied) return denied;

            if (await CallProcedureAsync("AddMySkill", "Failed to record the skill",
                    ("student_id", CurrentPersonId), ("skill_id", skillId)) is (true, var message))
            {
                Succeed("Skill added to your profile.", message);
            }
            return RedirectToAction("Profile");
        }

        // C3 Student Applications (a) BrowseOpenOpportunities(@type) and (c) ViewEligibleOpportunities(@student_id)
        public async Task<IActionResult> Opportunities(string? type, bool eligibleOnly = false)
        {
            if (Deny("Student") is { } denied) return denied;

            ViewBag.EligibleOnly = eligibleOnly;
            ViewBag.Type = type;

            DataTable? table = null;
            string? error = null;
            if (eligibleOnly)
            {
                (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewEligibleOpportunities(@id)",
                    "Could not load the opportunities you are eligible for", new SqlParameter("@id", CurrentPersonId!.Value));
            }
            else if (type != null && OpportunityTypes.Contains(type))
            {
                (table, error) = await TryQueryAsync("SELECT * FROM dbo.BrowseOpenOpportunities(@type)",
                    "Could not load open opportunities", new SqlParameter("@type", type));
            }

            if (table != null)
            {
                // The functions return titles only; link each row to its opportunity by title
                var open = await _context.Opportunities.AsNoTracking()
                    .Where(o => o.Status == "Open" && (eligibleOnly || o.Type == type))
                    .Select(o => new { o.OppId, o.Title }).ToListAsync();
                EnsureIdColumn(table, "opp_id", row =>
                    open.FirstOrDefault(o => o.Title == row["Title"]?.ToString())?.OppId);
            }

            ViewBag.Opportunities = table;
            ViewBag.Error = error;
            return View();
        }

        // C3 Student Applications (b): ViewOpportunityDetails(@opp_id)
        public async Task<IActionResult> Opportunity(int id)
        {
            if (Deny("Student") is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewOpportunityDetails(@id)",
                "Could not load the opportunity", new SqlParameter("@id", id));
            if (table != null && table.Rows.Count == 0)
            {
                Fail($"No opportunity exists with ID {id}. Choose one from the list.");
                return RedirectToAction("Opportunities");
            }
            ViewBag.OppId = id;
            ViewBag.Details = table;
            ViewBag.Error = error;
            ViewBag.AlreadyApplied = await _context.Applications.AnyAsync(a => a.OppId == id && a.StudentId == CurrentPersonId);
            return View();
        }

        // C3 Student Applications (d): SubmitApplication(@student_id, @opp_id, @info)
        [HttpPost]
        public async Task<IActionResult> Apply(int oppId, string? info)
        {
            if (Deny("Student") is { } denied) return denied;

            if (await CallProcedureAsync("SubmitApplication", "Your application was not submitted",
                    ("student_id", CurrentPersonId), ("opp_id", oppId), ("info", string.IsNullOrWhiteSpace(info) ? null : info.Trim())) is (true, var message))
            {
                Succeed("Application submitted.", message);
                return RedirectToAction("Applications");
            }
            return RedirectToAction("Opportunity", new { id = oppId });
        }

        // C3 Student Applications (f): ViewMyApplications(@student_id)
        public async Task<IActionResult> Applications()
        {
            if (Deny("Student") is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyApplications(@id)",
                "Could not load your applications", new SqlParameter("@id", CurrentPersonId!.Value));
            if (table != null)
            {
                // The function does not return the application ID; match by opportunity title and application date
                var mine = await _context.Applications.AsNoTracking().Where(a => a.StudentId == CurrentPersonId)
                    .Select(a => new { a.AppId, a.AppDate, a.Opp.Title }).ToListAsync();
                EnsureIdColumn(table, "app_id", row =>
                    mine.FirstOrDefault(a => a.Title == row["Opportunity Title"]?.ToString() &&
                                             row["Application Date"] is DateTime d && DateOnly.FromDateTime(d) == a.AppDate)?.AppId);
            }
            ViewBag.Applications = table;
            ViewBag.Error = error;
            return View();
        }

        // C3 Student Applications (e): WithdrawApplication(@app_id, @student_id)
        [HttpPost]
        public async Task<IActionResult> Withdraw(int appId)
        {
            if (Deny("Student") is { } denied) return denied;

            if (await CallProcedureAsync("WithdrawApplication", "The application was not withdrawn",
                    ("app_id", appId), ("student_id", CurrentPersonId)) is (true, var message))
            {
                Succeed("Application withdrawn.", message);
            }
            return RedirectToAction("Applications");
        }

        // C4 Selection (d): ViewMyInterviews(@student_id), split into upcoming and past
        public async Task<IActionResult> Interviews()
        {
            if (Deny("Student") is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyInterviews(@id) ORDER BY [Interview Date], [Interview Time]",
                "Could not load your interviews", new SqlParameter("@id", CurrentPersonId!.Value));
            if (table != null)
            {
                var today = DateTime.Today;
                var upcoming = table.Clone();
                var past = table.Clone();
                foreach (DataRow row in table.Rows)
                {
                    bool isPast = row["Interview Date"] is DateTime d && d.Date < today;
                    (isPast ? past : upcoming).ImportRow(row);
                }
                ViewBag.Upcoming = upcoming;
                ViewBag.Past = past;
            }
            ViewBag.Error = error;
            return View();
        }

        // C4 Participations (b): ViewMyParticipations(@student_id)
        public async Task<IActionResult> Participations()
        {
            if (Deny("Student") is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyParticipations(@id)",
                "Could not load your participations", new SqlParameter("@id", CurrentPersonId!.Value));
            ViewBag.Participations = table;
            ViewBag.Error = error;
            return View();
        }
    }
}
