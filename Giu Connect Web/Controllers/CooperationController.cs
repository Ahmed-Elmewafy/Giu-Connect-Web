using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 2 - Cooperation Agreements & Professor Visits, and
    // Component 5 - Dashboards (a), for GIU Academics acting as Cooperation Coordinators.
    public class CooperationController : PortalController
    {
        public static readonly string[] AgreementStatuses = { "Active", "Expired", "Terminated" };
        public static readonly string[] ActivityTypes = { "Lecture", "Meeting", "Workshop" };

        public CooperationController(GiuConnectContext context) : base(context)
        {
        }

        private const string Role = "GIUAcademic";

        private async Task LoadPartnerUniversitiesAsync() =>
            ViewBag.PartnerUniversities = await _context.PartnerUniversities.AsNoTracking()
                .OrderBy(p => p.Uni.Name)
                .Select(p => new LookupItem(p.UniId, p.Uni.Name + " (" + p.Uni.City + ", " + p.Uni.Country + ")"))
                .ToListAsync();

        private async Task LoadAgreementsAsync() =>
            ViewBag.Agreements = await _context.CooperationAgreements.AsNoTracking()
                .OrderBy(a => a.Title)
                .Select(a => new LookupItem(a.AgreementId, "#" + a.AgreementId + " " + a.Title + " - " + a.PartnerUni.Uni.Name + " (" + a.Status + ")"))
                .ToListAsync();

        // C2 Cooperation Agreements (a) and (b)
        public async Task<IActionResult> Agreements()
        {
            if (Deny(Role) is { } denied) return denied;

            await LoadPartnerUniversitiesAsync();
            await LoadAgreementsAsync();
            return View();
        }

        // C2 (a): CreateMobilityAgreement(@title, @scope, @start_date, @end_date, @partner_uni_id, @coordinator_id,
        //         @exchange_terms, @double_degree_terms, @seat_quota, @tuition_arrangement)
        [HttpPost]
        public async Task<IActionResult> CreateMobilityAgreement(string title, string scope, DateTime? startDate, DateTime? endDate, int partnerUniId,
            string exchangeTerms, string doubleDegreeTerms, int seatQuota, string tuitionArrangement)
        {
            if (Deny(Role) is { } denied) return denied;

            if (new[] { title, scope, exchangeTerms, doubleDegreeTerms, tuitionArrangement }.Any(string.IsNullOrWhiteSpace) || startDate == null || endDate == null)
            {
                Fail("Failed to create agreement: Please fill in every field.");
                return RedirectToAction("Agreements");
            }
            if (endDate < startDate)
            {
                Fail("Failed to create agreement: The end date must be on or after the start date.");
                return RedirectToAction("Agreements");
            }
            if (seatQuota <= 0)
            {
                Fail("Failed to create agreement: Seat quota must be greater than 0.");
                return RedirectToAction("Agreements");
            }

            if (await CallProcedureAsync("CreateMobilityAgreement", "Failed to create agreement",
                    ("title", title.Trim()), ("scope", scope.Trim()), ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date),
                    ("partner_uni_id", partnerUniId), ("coordinator_id", CurrentPersonId), ("exchange_terms", exchangeTerms.Trim()),
                    ("double_degree_terms", doubleDegreeTerms.Trim()), ("seat_quota", seatQuota), ("tuition_arrangement", tuitionArrangement.Trim())) is (true, var message))
            {
                Succeed($"Mobility agreement '{title}' created.", message);
            }
            return RedirectToAction("Agreements");
        }

        // C2 (b): UpdateAgreementStatus(@agreement_id, @status)
        [HttpPost]
        public async Task<IActionResult> UpdateAgreementStatus(int agreementId, string status)
        {
            if (Deny(Role) is { } denied) return denied;

            if (!AgreementStatuses.Contains(status))
            {
                Fail("Failed to update agreement: Choose a status from the list.");
                return RedirectToAction("Agreements");
            }

            if (await CallProcedureAsync("UpdateAgreementStatus", "Failed to update agreement",
                    ("agreement_id", agreementId), ("status", status)) is (true, var message))
            {
                Succeed($"Agreement #{agreementId} is now {status}.", message);
            }
            return RedirectToAction("Agreements");
        }

        // C2 (c): GetExpiringAgreements(@days_ahead)
        public async Task<IActionResult> Expiring(int? days)
        {
            if (Deny(Role) is { } denied) return denied;

            ViewBag.Days = days;
            if (days.HasValue)
            {
                if (days < 0)
                {
                    ViewBag.Error = "The number of days cannot be negative. Enter 0 or more.";
                }
                else
                {
                    var (table, error) = await TryQueryAsync("SELECT * FROM dbo.GetExpiringAgreements(@days) ORDER BY end_date",
                        "Could not load expiring agreements", new SqlParameter("@days", days.Value));
                    ViewBag.Agreements = table;
                    ViewBag.Error = error;
                }
            }
            return View();
        }

        // C2 (d): ViewPartnerHistory(@partner_uni_id)
        public async Task<IActionResult> PartnerHistory(int? uniId)
        {
            if (Deny(Role) is { } denied) return denied;

            await LoadPartnerUniversitiesAsync();
            ViewBag.UniId = uniId;
            if (uniId.HasValue)
            {
                var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewPartnerHistory(@id) ORDER BY start_date",
                    "Could not load the cooperation history", new SqlParameter("@id", uniId.Value));
                ViewBag.History = table;
                ViewBag.Error = error;
            }
            return View();
        }

        // C2 Professor Visits (a) and (b), with ViewMyCoordinatedVisits(@coordinator_id)
        public async Task<IActionResult> Visits()
        {
            if (Deny(Role) is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewMyCoordinatedVisits(@id) ORDER BY Start_Date",
                "Could not load your visits", new SqlParameter("@id", CurrentPersonId!.Value));
            ViewBag.MyVisits = table;
            ViewBag.Error = error;

            ViewBag.PartnerProfessors = await _context.PartnerProfessors.AsNoTracking()
                .OrderBy(p => p.Person.FullName)
                .Select(p => new LookupItem(p.PersonId, p.Title + " " + p.Person.FullName + " - " + p.Pdept.PartnerUni.Uni.Name))
                .ToListAsync();
            ViewBag.Faculties = await _context.Faculties.AsNoTracking().OrderBy(f => f.Name)
                .Select(f => new LookupItem(f.FacultyId, f.Name)).ToListAsync();
            await LoadAgreementsAsync();
            ViewBag.VisitChoices = await _context.ProfessorVisits.AsNoTracking()
                .Where(v => v.CoordinatorId == CurrentPersonId)
                .OrderBy(v => v.StartDate)
                .Select(v => new LookupItem(v.VisitId, "#" + v.VisitId + " " + v.PartnerProf.Person.FullName + " - " + v.Purpose))
                .ToListAsync();
            return View();
        }

        // C2 Professor Visits (a): ScheduleProfessorVisit(@partner_prof_id, @host_faculty_id, @coordinator_id, @agreement_id,
        //                          @start_date, @end_date, @purpose, @travel_arr, @accommodation_arr)
        [HttpPost]
        public async Task<IActionResult> ScheduleVisit(int partnerProfId, int hostFacultyId, int agreementId, DateTime? startDate, DateTime? endDate,
            string purpose, string? travelArr, string? accommodationArr)
        {
            if (Deny(Role) is { } denied) return denied;

            if (string.IsNullOrWhiteSpace(purpose) || startDate == null || endDate == null)
            {
                Fail("Failed to schedule visit: Purpose, start date and end date are required.");
                return RedirectToAction("Visits");
            }
            if (endDate < startDate)
            {
                Fail("Failed to schedule visit: The end date must be on or after the start date.");
                return RedirectToAction("Visits");
            }

            if (await CallProcedureAsync("ScheduleProfessorVisit", "Failed to schedule visit",
                    ("partner_prof_id", partnerProfId), ("host_faculty_id", hostFacultyId), ("coordinator_id", CurrentPersonId),
                    ("agreement_id", agreementId), ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date),
                    ("purpose", purpose.Trim()), ("travel_arr", Clean(travelArr)), ("accommodation_arr", Clean(accommodationArr))) is (true, var message))
            {
                Succeed("Professor visit scheduled.", message);
            }
            return RedirectToAction("Visits");
        }

        // C2 Professor Visits (b): AddAgendaItem(@visit_id, @activity_type, @title, @date_time, @location, @audience)
        [HttpPost]
        public async Task<IActionResult> AddAgendaItem(int visitId, string activityType, string title, DateTime? dateTime, string? location, string? audience)
        {
            if (Deny(Role) is { } denied) return denied;

            if (string.IsNullOrWhiteSpace(activityType) || string.IsNullOrWhiteSpace(title) || dateTime == null)
            {
                Fail("Failed to add agenda item: Activity type, title and date/time are required.");
                return RedirectToAction("Visits");
            }
            if (!ActivityTypes.Contains(activityType))
            {
                Fail("Failed to add agenda item: Choose a valid activity type from the list.");
                return RedirectToAction("Visits");
            }

            if (await CallProcedureAsync("AddAgendaItem", "Failed to add agenda item",
                    ("visit_id", visitId), ("activity_type", activityType), ("title", title.Trim()), ("date_time", dateTime.Value),
                    ("location", Clean(location)), ("audience", Clean(audience))) is (true, var message))
            {
                Succeed("Agenda item added.", message);
            }
            return RedirectToAction("Visits");
        }

        // C5 Dashboards (a): GetPartnerDashboard()
        public async Task<IActionResult> Dashboard()
        {
            if (Deny(Role) is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.GetPartnerDashboard() ORDER BY partner_university",
                "Could not load the partner dashboard");
            ViewBag.Dashboard = table;
            ViewBag.Error = error;
            return View();
        }

        public static readonly string[] VisitStatuses = { "Requested", "Active", "Completed" };

        // Research agreements, MoUs and agreement details: CreateResearchAgreement, CreateGeneralMoU,
        // AddAgreementProgram, AddAgreementSemester, AddAgreementResearchArea and GetAgreementSeatUsage(@agreement_id).
        public async Task<IActionResult> Setup(int? agreementId)
        {
            if (Deny(Role) is { } denied) return denied;

            var partners = await Lists.PartnerUniversities();
            var mobility = await Lists.MobilityAgreements();
            var research = await Lists.ResearchAgreements();
            string? noPartners = partners.Count == 0 ? "Ask a System Admin to add a partner university first." : null;
            string? noMobility = mobility.Count == 0 ? "Create a mobility agreement first." : null;

            var facts = new List<(string, string)>();
            if (agreementId.HasValue && mobility.Any(m => m.Id == agreementId))
            {
                var (usage, error) = await TryScalarAsync("SELECT dbo.GetAgreementSeatUsage(@id)",
                    "Could not read the seat usage", new SqlParameter("@id", agreementId.Value));
                facts.Add(("Seats used", error ?? (usage == null ? "0%" : Convert.ToDecimal(usage).ToString("0.##") + "%")));
            }

            List<FormField> Common() => new()
            {
                new("title", "Title") { MaxLength = 200 },
                new("scope", "Scope", "textarea") { MaxLength = 500 },
                new("startDate", "Start date", "date"),
                new("endDate", "End date", "date"),
                FormField.Select("partnerUniId", "Partner university", partners)
            };
            var researchFields = Common();
            researchFields.Add(new("ipTerms", "Intellectual property terms", "textarea", false) { MaxLength = 500 });
            researchFields.Add(new("fundingFramework", "Funding framework", "textarea", false) { MaxLength = 300 });
            var mouFields = Common();
            mouFields.Add(new("intent", "Intent", "textarea") { MaxLength = 500 });
            mouFields.Add(new("collabScope", "Collaboration scope", "textarea") { MaxLength = 500 });
            mouFields.Add(new("renewalTerms", "Renewal terms", "textarea", false) { MaxLength = 300 });

            return View("ActionPage", new ActionPage
            {
                Title = "Research Agreements & MoUs",
                Intro = "Create research agreements and memoranda of understanding, add programs, semesters and research areas to agreements, and check seat usage.",
                Forms =
                {
                    new ActionForm { Id = "research", Button = "Create research agreement", Action = "CreateResearchAgreement", Submit = "Create agreement", Unavailable = noPartners, Fields = researchFields },
                    new ActionForm { Id = "mou", Button = "Create general MoU", Action = "CreateGeneralMoU", Submit = "Create MoU", Unavailable = noPartners, Fields = mouFields },
                    new ActionForm
                    {
                        Id = "program", Button = "Add program to agreement", Action = "AddAgreementProgram", Submit = "Add program", Unavailable = noMobility,
                        Fields = { FormField.Select("agreementId", "Mobility agreement", mobility), FormField.Select("programId", "Program", await Lists.Programs()) }
                    },
                    new ActionForm
                    {
                        Id = "semester", Button = "Add semester to agreement", Action = "AddAgreementSemester", Submit = "Add semester", Unavailable = noMobility,
                        Fields = { FormField.Select("agreementId", "Mobility agreement", mobility), new("semester", "Semester") { MaxLength = 30, Placeholder = "Example: Fall 2027" } }
                    },
                    new ActionForm
                    {
                        Id = "area", Button = "Add research area to agreement", Action = "AddAgreementResearchArea", Submit = "Add area",
                        Unavailable = research.Count == 0 ? "Create a research agreement first." : null,
                        Fields = { FormField.Select("agreementId", "Research agreement", research), FormField.Select("areaId", "Research area", await Lists.ResearchAreas()) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "seats", Title = "Seat usage", Description = "Share of a mobility agreement's seat quota already taken by participations.",
                        Unavailable = noMobility,
                        Fields = { FormField.Select("agreementId", "Mobility agreement", mobility, agreementId) },
                        Shown = facts.Count > 0, Facts = facts
                    }
                }
            });
        }

        private bool ValidAgreement(string title, string scope, DateTime? startDate, DateTime? endDate, string what)
        {
            if (Clean(title) == null || Clean(scope) == null || startDate == null || endDate == null)
            {
                Fail($"Failed to create {what}: Title, scope and dates are required.");
                return false;
            }
            if (endDate < startDate)
            {
                Fail($"Failed to create {what}: The end date must be on or after the start date.");
                return false;
            }
            return true;
        }

        // CreateResearchAgreement(@title, @scope, @start_date, @end_date, @partner_uni_id, @coordinator_id, @ip_terms, @funding_framework)
        [HttpPost]
        public async Task<IActionResult> CreateResearchAgreement(string title, string scope, DateTime? startDate, DateTime? endDate, int partnerUniId,
            string? ipTerms, string? fundingFramework)
        {
            if (Deny(Role) is { } denied) return denied;
            if (ValidAgreement(title, scope, startDate, endDate, "research agreement"))
                await RunAsync("CreateResearchAgreement", "Failed to create research agreement", $"Research agreement '{title.Trim()}' created.",
                    ("title", title.Trim()), ("scope", scope.Trim()), ("start_date", startDate!.Value.Date), ("end_date", endDate!.Value.Date),
                    ("partner_uni_id", partnerUniId), ("coordinator_id", CurrentPersonId), ("ip_terms", Clean(ipTerms)), ("funding_framework", Clean(fundingFramework)));
            return RedirectToAction("Setup");
        }

        // CreateGeneralMoU(@title, @scope, @start_date, @end_date, @partner_uni_id, @coordinator_id, @intent, @collab_scope, @renewal_terms)
        [HttpPost]
        public async Task<IActionResult> CreateGeneralMoU(string title, string scope, DateTime? startDate, DateTime? endDate, int partnerUniId,
            string intent, string collabScope, string? renewalTerms)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(intent) == null || Clean(collabScope) == null) Fail("Failed to create MoU: Intent and collaboration scope are required.");
            else if (ValidAgreement(title, scope, startDate, endDate, "MoU"))
                await RunAsync("CreateGeneralMoU", "Failed to create MoU", $"MoU '{title.Trim()}' created.",
                    ("title", title.Trim()), ("scope", scope.Trim()), ("start_date", startDate!.Value.Date), ("end_date", endDate!.Value.Date),
                    ("partner_uni_id", partnerUniId), ("coordinator_id", CurrentPersonId), ("intent", intent.Trim()),
                    ("collab_scope", collabScope.Trim()), ("renewal_terms", Clean(renewalTerms)));
            return RedirectToAction("Setup");
        }

        [HttpPost]
        public async Task<IActionResult> AddAgreementProgram(int agreementId, int programId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("AddAgreementProgram", "Failed to add program", "Program added to the agreement.", ("agreement_id", agreementId), ("program_id", programId));
            return RedirectToAction("Setup", new { agreementId });
        }

        [HttpPost]
        public async Task<IActionResult> AddAgreementSemester(int agreementId, string semester)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(semester) == null) Fail("Failed to add semester: Enter the semester.");
            else await RunAsync("AddAgreementSemester", "Failed to add semester", "Semester added to the agreement.", ("agreement_id", agreementId), ("semester", semester.Trim()));
            return RedirectToAction("Setup", new { agreementId });
        }

        [HttpPost]
        public async Task<IActionResult> AddAgreementResearchArea(int agreementId, int areaId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("AddAgreementResearchArea", "Failed to add research area", "Research area added to the agreement.", ("agreement_id", agreementId), ("area_id", areaId));
            return RedirectToAction("Setup");
        }

        // Visit follow-up: NotifyVisitAgenda, UpdateVisitStatus, CompleteProfessorVisit, AddVisitOutcome
        // and ViewVisitsInPeriod(@start_date, @end_date).
        public async Task<IActionResult> FollowUp(DateTime? from, DateTime? to)
        {
            if (Deny(Role) is { } denied) return denied;

            var visits = await _context.ProfessorVisits.AsNoTracking()
                .Where(v => v.CoordinatorId == CurrentPersonId)
                .OrderByDescending(v => v.StartDate)
                .Select(v => new LookupItem(v.VisitId, "#" + v.VisitId + " " + v.PartnerProf.Person.FullName + ": " + v.Purpose + " (" + v.Status + ")"))
                .ToListAsync();
            string? none = visits.Count == 0 ? "You do not coordinate any visits yet." : null;
            FormField Visit() => FormField.Select("visitId", "Visit", visits);

            from ??= DateTime.Today.AddMonths(-1);
            to ??= DateTime.Today.AddMonths(3);
            DataTable? inPeriod = null;
            string? periodError = null;
            if (to < from) periodError = "The end of the period must be on or after its start.";
            else (inPeriod, periodError) = await TryQueryAsync("SELECT * FROM dbo.ViewVisitsInPeriod(@from, @to)",
                "Could not load the visits", new SqlParameter("@from", from.Value.Date), new SqlParameter("@to", to.Value.Date));

            return View("ActionPage", new ActionPage
            {
                Title = "Visit Follow-Up",
                Intro = "Send visit agendas, update visit status, record outcomes and close visits with a follow-up report.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "notify", Button = "Send agenda", Action = "NotifyVisitAgenda", Submit = "Send agenda", Unavailable = none,
                        Confirm = "Send this visit's agenda to the visiting professor?",
                        Fields = { Visit() }
                    },
                    new ActionForm
                    {
                        Id = "status", Button = "Change status", Action = "UpdateVisitStatus", Submit = "Change status", Unavailable = none,
                        Fields = { Visit(), FormField.Choice("status", "New status", VisitStatuses) }
                    },
                    new ActionForm
                    {
                        Id = "outcome", Button = "Add outcome", Action = "AddVisitOutcome", Submit = "Add outcome", Unavailable = none,
                        Fields = { Visit(), new("outcome", "Outcome") { MaxLength = 200 } }
                    },
                    new ActionForm
                    {
                        Id = "complete", Button = "Complete visit", Action = "CompleteVisit", Submit = "Complete visit", Unavailable = none,
                        Confirm = "Mark this visit as completed?",
                        Fields = { Visit(), new("followUpReport", "Follow-up report", "textarea") { MaxLength = 1000 } }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "period", Title = "Visits in a period",
                        Fields = { new("from", "From", "date") { Value = from.Value.ToString("yyyy-MM-dd") }, new("to", "To", "date") { Value = to.Value.ToString("yyyy-MM-dd") } },
                        Table = inPeriod, Error = periodError, EmptyMessage = "No visits in this period."
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> NotifyVisitAgenda(int visitId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("NotifyVisitAgenda", "Failed to send agenda", "Agenda sent to the visiting professor.", ("visit_id", visitId));
            return RedirectToAction("FollowUp");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateVisitStatus(int visitId, string status)
        {
            if (Deny(Role) is { } denied) return denied;
            if (!VisitStatuses.Contains(status)) Fail("Failed to change status: Choose a status from the list.");
            else await RunAsync("UpdateVisitStatus", "Failed to change status", $"Visit is now {status}.", ("visit_id", visitId), ("status", status));
            return RedirectToAction("FollowUp");
        }

        [HttpPost]
        public async Task<IActionResult> AddVisitOutcome(int visitId, string outcome)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(outcome) == null) Fail("Failed to add outcome: Enter the outcome.");
            else await RunAsync("AddVisitOutcome", "Failed to add outcome", "Outcome added.", ("visit_id", visitId), ("outcome", outcome.Trim()));
            return RedirectToAction("FollowUp");
        }

        [HttpPost]
        public async Task<IActionResult> CompleteVisit(int visitId, string followUpReport)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(followUpReport) == null) Fail("Failed to complete visit: Write the follow-up report.");
            else await RunAsync("CompleteProfessorVisit", "Failed to complete visit", "Visit completed.", ("visit_id", visitId), ("follow_up_report", followUpReport.Trim()));
            return RedirectToAction("FollowUp");
        }

        // Reports: GetFacultyDashboard(@faculty_id), GetTopPartners(@top_n), RankPartnersByActivity() and GetMobilityTrend()
        public async Task<IActionResult> Reports(int? facultyId, int? top)
        {
            if (Deny(Role) is { } denied) return denied;

            var faculties = await Lists.Faculties();
            top = top is > 0 ? top : 5;
            DataTable? faculty = null;
            string? facultyError = null;
            if (facultyId.HasValue)
                (faculty, facultyError) = await TryQueryAsync("SELECT * FROM dbo.GetFacultyDashboard(@id)",
                    "Could not load the faculty dashboard", new SqlParameter("@id", facultyId.Value));
            var (topPartners, topError) = await TryQueryAsync("SELECT * FROM dbo.GetTopPartners(@n)",
                "Could not load the top partners", new SqlParameter("@n", top.Value));
            var (ranking, rankingError) = await TryQueryAsync("SELECT * FROM dbo.RankPartnersByActivity()", "Could not rank the partners");
            var (trend, trendError) = await TryQueryAsync("SELECT * FROM dbo.GetMobilityTrend()", "Could not load the mobility trend");

            return View("ActionPage", new ActionPage
            {
                Title = "Cooperation Reports",
                Intro = "Faculty activity, the most active partner universities and how mobility changes from year to year.",
                Reports =
                {
                    new ReportSection
                    {
                        Id = "faculty", Title = "Faculty dashboard",
                        Fields = { FormField.Select("facultyId", "Faculty", faculties, facultyId) },
                        Keep = { ["top"] = top.ToString() },
                        Shown = facultyId.HasValue, Table = faculty, Error = facultyError
                    },
                    new ReportSection
                    {
                        Id = "top", Title = "Top partner universities",
                        Fields = { new("top", "How many", "number") { Value = top.ToString(), Min = "1" } },
                        Keep = { ["facultyId"] = facultyId?.ToString() },
                        Table = topPartners, Error = topError, EmptyMessage = "There are no partner universities yet."
                    },
                    new ReportSection { Id = "rank", Title = "Partners ranked by activity", Table = ranking, Error = rankingError, EmptyMessage = "There are no partner universities yet." },
                    new ReportSection { Id = "trend", Title = "Mobility trend by year", Table = trend, Error = trendError, EmptyMessage = "There are no mobilities yet." }
                }
            });
        }
    }
}
