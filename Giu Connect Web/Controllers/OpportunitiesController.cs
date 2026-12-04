using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 3 - Opportunities, Component 4 - Selection & Participations and Component 5 - Dashboards (b),
    // for GIU Academics acting as Program Coordinators, plus thesis topic submission for Topic Providers.
    public class OpportunitiesController : PortalController
    {
        public static readonly string[] LocationModes = { "Egypt", "Germany", "Hybrid", "Online" };
        public static readonly string[] InterviewModes = { "Online", "Egypt", "Germany", "Hybrid" };

        private const string CoordinatorRole = "GIUAcademic";

        public OpportunitiesController(GiuConnectContext context) : base(context)
        {
        }

        private async Task LoadAgreementsAsync() =>
            ViewBag.Agreements = await _context.CooperationAgreements.AsNoTracking()
                .Where(a => a.Status == "Active")
                .OrderBy(a => a.Title)
                .Select(a => new LookupItem(a.AgreementId, "#" + a.AgreementId + " " + a.Title + " - " + a.PartnerUni.Uni.Name))
                .ToListAsync();

        private async Task LoadOpportunitiesAsync() =>
            ViewBag.OpportunityChoices = await _context.Opportunities.AsNoTracking()
                .OrderBy(o => o.Title)
                .Select(o => new LookupItem(o.OppId, "#" + o.OppId + " " + o.Title + " (" + o.Type + ", " + o.Status + ")"))
                .ToListAsync();

        // C3 Opportunities (a) and (b)
        public async Task<IActionResult> Index()
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            ViewBag.Universities = await _context.Universities.AsNoTracking().OrderBy(u => u.Name)
                .Select(u => new LookupItem(u.UniId, u.Name + " (" + u.City + ", " + u.Country + ")")).ToListAsync();
            ViewBag.Programs = await _context.Programs.AsNoTracking().OrderBy(p => p.Name)
                .Select(p => new LookupItem(p.ProgramId, p.Name)).ToListAsync();
            await LoadAgreementsAsync();
            await LoadOpportunitiesAsync();
            return View();
        }

        // C3 Opportunities (a): CreateShortProgram(@title, @description, @app_open_date, @app_close_date, @capacity, @location_mode,
        //                       @agreement_id, @duration, @location, @hosting_arrangements, @host_uni_id)
        [HttpPost]
        public async Task<IActionResult> CreateShortProgram(string title, string description, DateTime? appOpenDate, DateTime? appCloseDate, int capacity,
            string locationMode, int? agreementId, string duration, string location, string hostingArrangements, int hostUniId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            if (new[] { title, description, locationMode, duration, location, hostingArrangements }.Any(string.IsNullOrWhiteSpace) ||
                appOpenDate == null || appCloseDate == null)
            {
                Fail("Failed to create short program: Please fill in every required field.");
                return RedirectToAction("Index");
            }

            if (await CallProcedureAsync("CreateShortProgram", "Failed to create short program",
                    ("title", title.Trim()), ("description", description.Trim()), ("app_open_date", appOpenDate.Value.Date),
                    ("app_close_date", appCloseDate.Value.Date), ("capacity", capacity), ("location_mode", locationMode),
                    ("agreement_id", agreementId), ("duration", duration.Trim()), ("location", location.Trim()),
                    ("hosting_arrangements", hostingArrangements.Trim()), ("host_uni_id", hostUniId)) is (true, var message))
            {
                Succeed($"Short program '{title}' created.", message);
            }
            return RedirectToAction("Index");
        }

        // C3 Opportunities (b): AddEligibleProgram(@opp_id, @program_id)
        [HttpPost]
        public async Task<IActionResult> AddEligibleProgram(int oppId, int programId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            if (await CallProcedureAsync("AddEligibleProgram", "Failed to add eligible program",
                    ("opp_id", oppId), ("program_id", programId)) is (true, var message))
            {
                Succeed("Program added to the opportunity.", message);
            }
            return RedirectToAction("Index");
        }

        // C4 Selection (a): ViewOpportunityApplications(@opp_id); choosing an application shows its actions
        public async Task<IActionResult> Applications(int? oppId, int? appId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            await LoadOpportunitiesAsync();
            ViewBag.OppId = oppId;
            ViewBag.AppId = appId;
            if (oppId.HasValue)
            {
                var (table, error) = await TryQueryAsync("SELECT * FROM dbo.ViewOpportunityApplications(@id) ORDER BY app_date",
                    "Could not load the applications", new SqlParameter("@id", oppId.Value));
                ViewBag.Applications = table;
                ViewBag.Error = error;
            }
            return View();
        }

        // C4 Selection (b): ScheduleInterview(@app_id, @date, @time, @location_mode)
        [HttpPost]
        public async Task<IActionResult> ScheduleInterview(int oppId, int appId, DateTime? date, TimeSpan? time, string locationMode)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            if (date == null || time == null || string.IsNullOrWhiteSpace(locationMode))
            {
                Fail("Failed to schedule interview: Date, time and interview mode are required.");
            }
            else if (await CallProcedureAsync("ScheduleInterview", "Failed to schedule interview",
                         ("app_id", appId), ("date", date.Value.Date), ("time", time.Value), ("location_mode", locationMode)) is (true, var message))
            {
                Succeed($"Interview scheduled for application #{appId}.", message);
            }
            return RedirectToAction("Applications", new { oppId, appId });
        }

        // C4 Selection (c): DecideApplication(@app_id, @status)
        [HttpPost]
        public async Task<IActionResult> Decide(int oppId, int appId, string status)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            if (status != "Accepted" && status != "Rejected")
            {
                Fail("Failed to record decision: Choose Accept or Reject.");
            }
            else if (await CallProcedureAsync("DecideApplication", "Failed to record decision",
                         ("app_id", appId), ("status", status)) is (true, var message))
            {
                Succeed($"Application #{appId} {status.ToLower()}.", message);
            }
            return RedirectToAction("Applications", new { oppId, appId });
        }

        // C4 Participations (a): CreateParticipation(@app_id, @start_date, @end_date)
        [HttpPost]
        public async Task<IActionResult> CreateParticipation(int oppId, int appId, DateTime? startDate, DateTime? endDate)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            if (startDate == null || endDate == null)
            {
                Fail("Failed to create participation: Start and end dates are required.");
            }
            else if (await CallProcedureAsync("CreateParticipation", "Failed to create participation",
                         ("app_id", appId), ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date)) is (true, var message))
            {
                Succeed($"Participation created for application #{appId}.", message);
            }
            return RedirectToAction("Applications", new { oppId, appId });
        }

        // C5 Dashboards (b): GetOpportunityFillRates()
        public async Task<IActionResult> FillRates()
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            var (table, error) = await TryQueryAsync("SELECT * FROM dbo.GetOpportunityFillRates() ORDER BY fill_percentage DESC",
                "Could not load fill rates");
            ViewBag.FillRates = table;
            ViewBag.Error = error;
            return View();
        }

        // C3 Opportunities (c): Topic Providers submit a thesis topic
        [HttpGet]
        public async Task<IActionResult> SubmitTopic()
        {
            if (Deny("TopicProvider") is { } denied) return denied;

            ViewBag.Supervisors = await _context.GiuAcademics.AsNoTracking().OrderBy(a => a.Person.FullName)
                .Select(a => new LookupItem(a.PersonId, a.AcademicRank + " " + a.Person.FullName)).ToListAsync();
            ViewBag.CoSupervisors = await _context.PartnerProfessors.AsNoTracking().OrderBy(p => p.Person.FullName)
                .Select(p => new LookupItem(p.PersonId, p.Title + " " + p.Person.FullName + " - " + p.Pdept.PartnerUni.Uni.Name)).ToListAsync();
            ViewBag.IsAcademic = HasRole("GIUAcademic");
            ViewBag.Me = CurrentPersonId;
            await LoadAgreementsAsync();
            return View();
        }

        // SubmitThesisTopic(@provider_id, @title, @description, @app_open_date, @app_close_date, @capacity, @location_mode, @agreement_id,
        //                   @expected_outcomes, @funding_info, @travel_info, @accommodation_info, @supervisor_id, @co_supervisor_id)
        [HttpPost]
        public async Task<IActionResult> SubmitTopic(string title, string description, DateTime? appOpenDate, DateTime? appCloseDate, int capacity,
            string locationMode, int? agreementId, string expectedOutcomes, string? fundingInfo, string? travelInfo, string? accommodationInfo,
            int supervisorId, int? coSupervisorId)
        {
            if (Deny("TopicProvider") is { } denied) return denied;

            static string? Optional(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            if (new[] { title, description, expectedOutcomes, locationMode }.Any(string.IsNullOrWhiteSpace) || appOpenDate == null || appCloseDate == null)
            {
                Fail("Failed to submit topic: Please fill in every required field.");
                return RedirectToAction("SubmitTopic");
            }

            if (await CallProcedureAsync("SubmitThesisTopic", "Failed to submit topic",
                    ("provider_id", CurrentPersonId), ("title", title.Trim()), ("description", description.Trim()),
                    ("app_open_date", appOpenDate.Value.Date), ("app_close_date", appCloseDate.Value.Date), ("capacity", capacity),
                    ("location_mode", locationMode), ("agreement_id", agreementId), ("expected_outcomes", expectedOutcomes.Trim()),
                    ("funding_info", Optional(fundingInfo)), ("travel_info", Optional(travelInfo)), ("accommodation_info", Optional(accommodationInfo)),
                    ("supervisor_id", supervisorId), ("co_supervisor_id", coSupervisorId)) is (true, var message))
            {
                Succeed($"Thesis topic '{title}' submitted.", message);
            }
            return RedirectToAction("SubmitTopic");
        }
    }
}
