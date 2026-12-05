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

        // C1 Student Profiles (a): the full profile and edit page lives at /Account/Profile.
        public IActionResult Profile() => RedirectToAction("Profile", "Account");

        // C1 Student Profiles (b): UpdateStudentProfile(@person_id, @current_semester, @language_level, @cv)
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(int currentSemester, string languageLevel, string cv)
        {
            if (Deny("Student") is { } denied) return denied;

            if (currentSemester <= 0 || string.IsNullOrWhiteSpace(languageLevel) || string.IsNullOrWhiteSpace(cv))
            {
                Fail("Failed to update profile: Current semester must be greater than 0, and language level and CV cannot be empty.");
                return RedirectToAction("Profile", "Account");
            }

            if (await CallProcedureAsync("UpdateStudentProfile", "Failed to update profile",
                    ("person_id", CurrentPersonId), ("current_semester", currentSemester), ("language_level", languageLevel.Trim()), ("cv", cv.Trim())) is (true, var message))
            {
                Succeed("Your profile was updated.", message);
            }
            return RedirectToAction("Profile", "Account");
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
            return RedirectToAction("Profile", "Account");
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
            return RedirectToAction("Profile", "Account");
        }

        // Location modes allowed by the Opportunity table, used by the location filter.
        public static readonly string[] LocationModes = { "Germany", "Egypt", "Hybrid", "Online" };

        // C3 Student Applications (a) BrowseOpenOpportunities(@type) and (c) ViewEligibleOpportunities(@student_id).
        // The rows come from the Milestone 2 functions; the filters only narrow down what they returned.
        public async Task<IActionResult> Opportunities(string? type, string? location, int? closingWithin,
            bool eligibleOnly = false, bool freeSeatsOnly = false, string? search = null)
        {
            if (Deny("Student") is { } denied) return denied;

            type = OpportunityTypes.Contains(type) ? type : null;
            location = LocationModes.Contains(location) ? location : null;
            closingWithin = closingWithin is > 0 ? closingWithin : null;
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            ViewBag.Type = type;
            ViewBag.Location = location;
            ViewBag.ClosingWithin = closingWithin;
            ViewBag.EligibleOnly = eligibleOnly;
            ViewBag.FreeSeatsOnly = freeSeatsOnly;
            ViewBag.Search = search;

            // BrowseOpenOpportunities takes one type, so "all types" calls it once per type and joins the rows.
            DataTable? table = null;
            string? error = null;
            foreach (var t in type != null ? new[] { type } : OpportunityTypes)
            {
                var (rows, rowsError) = await TryQueryAsync("SELECT * FROM dbo.BrowseOpenOpportunities(@type)",
                    "Could not load open opportunities", new SqlParameter("@type", t));
                if (rows == null) { error = rowsError; table = null; break; }
                if (table == null)
                {
                    table = rows.Clone();
                    table.Columns.Add("Type", typeof(string)).SetOrdinal(Math.Min(1, table.Columns.Count - 1));
                }
                foreach (DataRow r in rows.Rows)
                {
                    var copy = table.NewRow();
                    foreach (DataColumn c in rows.Columns) copy[c.ColumnName] = r[c];
                    copy["Type"] = t;
                    table.Rows.Add(copy);
                }
            }

            // "Only ones I'm eligible for" keeps the rows that ViewEligibleOpportunities also returns.
            HashSet<string>? eligibleTitles = null;
            if (table != null && eligibleOnly)
            {
                var (eligible, eligibleError) = await TryQueryAsync("SELECT * FROM dbo.ViewEligibleOpportunities(@id)",
                    "Could not load the opportunities you are eligible for", new SqlParameter("@id", CurrentPersonId!.Value));
                if (eligible == null) { error = eligibleError; table = null; }
                else eligibleTitles = eligible.Rows.Cast<DataRow>().Select(r => r["Title"]?.ToString() ?? "").ToHashSet();
            }

            if (table != null)
            {
                var lastDay = closingWithin.HasValue ? DateTime.Today.AddDays(closingWithin.Value) : (DateTime?)null;
                foreach (var r in table.Rows.Cast<DataRow>().ToList())
                {
                    bool keep =
                        (eligibleTitles == null || eligibleTitles.Contains(r["Title"]?.ToString() ?? "")) &&
                        (location == null || string.Equals(r["Location Mode"]?.ToString(), location, StringComparison.OrdinalIgnoreCase)) &&
                        (lastDay == null || (r["Closing Date"] is DateTime close && close.Date <= lastDay)) &&
                        (!freeSeatsOnly || (r["Remaining Seats"] is int seats && seats > 0)) &&
                        (search == null ||
                         (r["Title"]?.ToString() ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                         (r["Description"]?.ToString() ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));
                    if (!keep) table.Rows.Remove(r);
                }

                // The functions return titles only; link each row to its opportunity by title
                var open = await _context.Opportunities.AsNoTracking()
                    .Where(o => o.Status == "Open")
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

            // CheckEligibility(@student_id, @opp_id) and ViewMissingRequirements(@student_id, @opp_id)
            var me = new SqlParameter("@s", CurrentPersonId!.Value);
            var (eligible, eligibleError) = await TryScalarAsync("SELECT dbo.CheckEligibility(@s, @o)",
                "Could not check your eligibility", me, new SqlParameter("@o", id));
            ViewBag.Eligible = eligible as bool?;
            ViewBag.EligibleError = eligibleError;
            var (missing, missingError) = await TryQueryAsync("SELECT * FROM dbo.ViewMissingRequirements(@s, @o)",
                "Could not check your missing requirements", new SqlParameter("@s", CurrentPersonId!.Value), new SqlParameter("@o", id));
            ViewBag.Missing = missing;
            ViewBag.MissingError = missingError;

            // HasAcceptedThesis(@student_id): a student with an accepted thesis is told before applying to another one
            if (await _context.ThesisTopics.AnyAsync(t => t.OppId == id))
            {
                var (hasThesis, _) = await TryScalarAsync("SELECT dbo.HasAcceptedThesis(@s)", "Could not check your thesis",
                    new SqlParameter("@s", CurrentPersonId!.Value));
                ViewBag.HasAcceptedThesis = hasThesis is true;
            }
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
            ViewBag.MyApps = await _context.Applications.AsNoTracking()
                .Where(a => a.StudentId == CurrentPersonId)
                .OrderByDescending(a => a.AppDate)
                .Select(a => new LookupItem(a.AppId, a.Opp.Title + " (" + a.Status + ")")).ToListAsync();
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

        public static readonly string[] DocumentTypes = { "CV", "Transcript", "Motivation Letter", "Language Certificate" };
        public static readonly string[] FundingTypes = { "Research Grant", "Mobility Fund", "Scholarship" };

        // UploadApplicationDocument(@app_id, @doc_type, @file_ref)
        [HttpPost]
        public async Task<IActionResult> UploadDocument(int appId, string docType, string fileRef)
        {
            if (Deny("Student") is { } denied) return denied;
            if (!await _context.Applications.AnyAsync(a => a.AppId == appId && a.StudentId == CurrentPersonId))
                Fail("Failed to add document: Choose one of your own applications.");
            else if (!DocumentTypes.Contains(docType) || Clean(fileRef) == null)
                Fail("Failed to add document: Choose the document type and enter a link to the file.");
            else
                await RunAsync("UploadApplicationDocument", "Failed to add document", $"{docType} added to your application.",
                    ("app_id", appId), ("doc_type", docType), ("file_ref", fileRef.Trim()));
            return RedirectToAction("Applications");
        }

        // AddInterest(@person_id, @interest). The form is on the profile edit page.
        [HttpPost]
        public async Task<IActionResult> AddInterest(string interest)
        {
            if (Deny("Student") is { } denied) return denied;
            if (Clean(interest) == null) Fail("Failed to add interest: Enter an interest.");
            else await RunAsync("AddInterest", "Failed to add interest", "Interest added to your profile.",
                ("person_id", CurrentPersonId), ("interest", interest.Trim()));
            return RedirectToAction("Profile", "Account");
        }

        // RecommendThesisTopics(@student_id)
        public async Task<IActionResult> Recommendations()
        {
            if (Deny("Student") is { } denied) return denied;
            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.RecommendThesisTopics(@id)",
                "Could not load your recommendations", new SqlParameter("@id", CurrentPersonId!.Value));
            return View("ActionPage", new ActionPage
            {
                Title = "Recommended Thesis Topics",
                Intro = "Open thesis topics ranked by how well they match your program's fields and your skills.",
                Reports = { new ReportSection { Id = "topics", Title = "Recommended for you", Table = table, Error = error, EmptyMessage = "There are no open thesis topics to recommend right now." } }
            });
        }

        // BrowseFunding(@type)
        public async Task<IActionResult> Funding(string? type)
        {
            if (Deny("Student") is { } denied) return denied;
            if (type != null && !FundingTypes.Contains(type)) type = null;
            DataTable? table = null;
            string? error = null;
            if (type != null)
            {
                (table, error) = await TryQueryAsync("SELECT * FROM dbo.BrowseFunding(@type)",
                    "Could not load the funding opportunities", new SqlParameter("@type", type));
            }
            return View("ActionPage", new ActionPage
            {
                Title = "Funding Opportunities",
                Intro = "Open grants, mobility funds and scholarships, with the earliest deadline first.",
                Reports =
                {
                    new ReportSection
                    {
                        Id = "funding", Title = type ?? "Funding opportunities",
                        Fields = { FormField.Choice("type", "Type of funding", FundingTypes, type) },
                        Shown = type != null,
                        Table = table, Error = error,
                        EmptyMessage = type == null ? "Select a funding type above." : $"There are no open {type.ToLower()} opportunities right now."
                    }
                }
            });
        }

        // ViewMyCourseEquivalencies(@student_id)
        public async Task<IActionResult> CourseEquivalencies()
        {
            if (Deny("Student") is { } denied) return denied;
            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyCourseEquivalencies(@id)",
                "Could not load your course equivalencies", new SqlParameter("@id", CurrentPersonId!.Value));
            return View("ActionPage", new ActionPage
            {
                Title = "My Course Equivalencies",
                Intro = "Courses taken abroad during your mobility and the GIU courses they count for.",
                Reports = { new ReportSection { Id = "eq", Title = "Course equivalencies", Table = table, Error = error, EmptyMessage = "No course equivalencies have been recorded for you yet." } }
            });
        }
    }
}
