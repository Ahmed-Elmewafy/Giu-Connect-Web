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

            if (await CallProcedureAsync("ScheduleProfessorVisit", "Failed to schedule visit",
                    ("partner_prof_id", partnerProfId), ("host_faculty_id", hostFacultyId), ("coordinator_id", CurrentPersonId),
                    ("agreement_id", agreementId), ("start_date", startDate.Value.Date), ("end_date", endDate.Value.Date),
                    ("purpose", purpose.Trim()), ("travel_arr", travelArr), ("accommodation_arr", accommodationArr)) is (true, var message))
            {
                Succeed("Professor visit scheduled.", message);
            }
            return RedirectToAction("Visits");
        }

        // C2 Professor Visits (b): AddAgendaItem(@visit_id, @activity_type, @title, @date_time, @location, @audience)
        [HttpPost]
        public async Task<IActionResult> AddAgendaItem(int visitId, string activityType, string title, DateTime? dateTime, string location, string audience)
        {
            if (Deny(Role) is { } denied) return denied;

            if (new[] { activityType, title, location, audience }.Any(string.IsNullOrWhiteSpace) || dateTime == null)
            {
                Fail("Failed to add agenda item: Please fill in every field.");
                return RedirectToAction("Visits");
            }

            if (await CallProcedureAsync("AddAgendaItem", "Failed to add agenda item",
                    ("visit_id", visitId), ("activity_type", activityType), ("title", title.Trim()), ("date_time", dateTime.Value),
                    ("location", location.Trim()), ("audience", audience.Trim())) is (true, var message))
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
    }
}
