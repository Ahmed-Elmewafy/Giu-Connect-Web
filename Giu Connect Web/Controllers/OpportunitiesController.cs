using System.Data;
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
            if (!LocationModes.Contains(locationMode))
            {
                Fail("Failed to create short program: Choose a valid location mode from the list.");
                return RedirectToAction("Index");
            }
            if (appCloseDate < appOpenDate)
            {
                Fail("Failed to create short program: The closing date must be on or after the opening date.");
                return RedirectToAction("Index");
            }
            if (capacity <= 0)
            {
                Fail("Failed to create short program: Capacity must be greater than 0.");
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

                // GetRemainingCapacity(@opp_id), shown next to the accept and reject buttons
                var (remaining, remainingError) = await TryScalarAsync("SELECT dbo.GetRemainingCapacity(@id)",
                    "Could not read the remaining capacity", new SqlParameter("@id", oppId.Value));
                ViewBag.RemainingCapacity = remainingError ?? remaining?.ToString() ?? "-";
            }
            if (appId.HasValue)
            {
                ViewBag.AppInterviews = await _context.Interviews.AsNoTracking()
                    .Where(i => i.AppId == appId)
                    .OrderBy(i => i.Date).ThenBy(i => i.Time)
                    .Select(i => new LookupItem(i.InterviewId, "#" + i.InterviewId + " on " + i.Date.ToString() + " at " + i.Time.ToString() + " (" + i.LocationMode + ")"))
                    .ToListAsync();
                ViewBag.Interviewers = await _context.Interviewers.AsNoTracking()
                    .OrderBy(i => i.Person.FullName)
                    .Select(i => new LookupItem(i.InterviewerId, i.Person.FullName + " (" + i.Role + ")"))
                    .ToListAsync();
            }
            return View();
        }

        // AssignInterviewer(@interview_id, @interviewer_id)
        [HttpPost]
        public async Task<IActionResult> AssignInterviewer(int oppId, int appId, int interviewId, int interviewerId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            await RunAsync("AssignInterviewer", "Failed to assign interviewer", "Interviewer assigned.",
                ("interview_id", interviewId), ("interviewer_id", interviewerId));
            return RedirectToAction("Applications", new { oppId, appId });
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
                // NotifyApplicationStatus(@app_id) tells the student about the decision
                var notified = await CallProcedureAsync("NotifyApplicationStatus", "The decision was saved, but the student could not be notified",
                    ("app_id", appId));
                if (notified.ok)
                    Succeed($"{message ?? $"Application #{appId} {status.ToLower()}."} The student has been notified.", null);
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
            else if (endDate < startDate)
            {
                Fail("Failed to create participation: The end date must be on or after the start date.");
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

        public static readonly string[] OpportunityStatuses = { "Open", "Closed", "Cancelled" };

        // Program Coordinator: create mobility programs and set an opportunity's requirements and status.
        // CreateMobilityProgram, AddOpportunityField, AddOpportunityPrerequisite, AddRequiredSkill,
        // AddLanguageRequirement, AddRelevantDate and UpdateOpportunityStatus.
        public async Task<IActionResult> Requirements()
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            var opportunities = await Lists.Opportunities();
            var universities = await Lists.Universities();
            var agreements = await _context.CooperationAgreements.AsNoTracking()
                .Where(a => a.Status == "Active").OrderBy(a => a.Title)
                .Select(a => new LookupItem(a.AgreementId, "#" + a.AgreementId + " " + a.Title)).ToListAsync();
            string? none = opportunities.Count == 0 ? "There are no opportunities yet." : null;
            FormField Opp() => FormField.Select("oppId", "Opportunity", opportunities);

            return View("ActionPage", new ActionPage
            {
                Title = "Mobility Programs & Requirements",
                Intro = "Create mobility programs, then set what students need for any opportunity: fields, prerequisite courses, skills, language and key dates.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "mobility", Button = "Create mobility program", Action = "CreateMobilityProgram", Submit = "Create program",
                        Unavailable = universities.Count < 2 ? "At least two universities are needed (sending and host)." : null,
                        Fields =
                        {
                            new("title", "Title") { MaxLength = 200 },
                            new("description", "Description", "textarea") { MaxLength = 1000 },
                            new("appOpenDate", "Applications open", "date"),
                            new("appCloseDate", "Applications close", "date"),
                            new("capacity", "Capacity", "number") { Min = "1" },
                            FormField.Choice("locationMode", "Location mode", LocationModes),
                            FormField.Select("agreementId", "Cooperation agreement", agreements, required: false),
                            new("mobilityType", "Mobility type") { MaxLength = 50, Placeholder = "Example: Exchange Semester" },
                            new("duration", "Duration") { MaxLength = 50, Placeholder = "Example: 1 semester" },
                            FormField.Select("sendingUniId", "Sending university", universities),
                            FormField.Select("hostUniId", "Host university", universities)
                        }
                    },
                    new ActionForm
                    {
                        Id = "field", Button = "Add field", Action = "AddField", Submit = "Add field", Unavailable = none,
                        Fields = { Opp(), FormField.Select("fieldId", "Field", await Lists.Fields()) }
                    },
                    new ActionForm
                    {
                        Id = "prereq", Button = "Add prerequisite course", Action = "AddPrerequisite", Submit = "Add course", Unavailable = none,
                        Fields = { Opp(), FormField.Select("courseId", "Course", await Lists.Courses()) }
                    },
                    new ActionForm
                    {
                        Id = "skill", Button = "Add required skill", Action = "AddSkill", Submit = "Add skill", Unavailable = none,
                        Fields = { Opp(), FormField.Select("skillId", "Skill", await Lists.Skills()) }
                    },
                    new ActionForm
                    {
                        Id = "language", Button = "Add language requirement", Action = "AddLanguage", Submit = "Add requirement", Unavailable = none,
                        Fields = { Opp(), new("languageReq", "Language requirement") { MaxLength = 50, Placeholder = "Example: English B2" } }
                    },
                    new ActionForm
                    {
                        Id = "date", Button = "Add relevant date", Action = "AddDate", Submit = "Add date", Unavailable = none,
                        Fields = { Opp(), new("relevantDate", "Date", "date") }
                    },
                    new ActionForm
                    {
                        Id = "status", Button = "Change status", Action = "UpdateStatus", Submit = "Change status", Unavailable = none,
                        Confirm = "Change this opportunity's status?",
                        Fields = { Opp(), FormField.Choice("status", "New status", OpportunityStatuses) }
                    }
                }
            });
        }

        // CreateMobilityProgram(@title, @description, @app_open_date, @app_close_date, @capacity, @location_mode,
        //                       @agreement_id, @mobility_type, @duration, @sending_uni_id, @host_uni_id)
        [HttpPost]
        public async Task<IActionResult> CreateMobilityProgram(string title, string description, DateTime? appOpenDate, DateTime? appCloseDate, int capacity,
            string locationMode, int? agreementId, string mobilityType, string duration, int sendingUniId, int hostUniId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (new[] { title, description, locationMode, mobilityType, duration }.Any(string.IsNullOrWhiteSpace) || appOpenDate == null || appCloseDate == null)
                Fail("Failed to create mobility program: Please fill in every required field.");
            else if (!LocationModes.Contains(locationMode))
                Fail("Failed to create mobility program: Choose a valid location mode from the list.");
            else if (appCloseDate < appOpenDate)
                Fail("Failed to create mobility program: The closing date must be on or after the opening date.");
            else if (capacity <= 0)
                Fail("Failed to create mobility program: Capacity must be greater than 0.");
            else if (sendingUniId == hostUniId)
                Fail("Failed to create mobility program: The sending and host universities must be different.");
            else
                await RunAsync("CreateMobilityProgram", "Failed to create mobility program", $"Mobility program '{title.Trim()}' created.",
                    ("title", title.Trim()), ("description", description.Trim()), ("app_open_date", appOpenDate.Value.Date),
                    ("app_close_date", appCloseDate.Value.Date), ("capacity", capacity), ("location_mode", locationMode),
                    ("agreement_id", agreementId), ("mobility_type", mobilityType.Trim()), ("duration", duration.Trim()),
                    ("sending_uni_id", sendingUniId), ("host_uni_id", hostUniId));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> AddField(int oppId, int fieldId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            await RunAsync("AddOpportunityField", "Failed to add field", "Field added to the opportunity.", ("opp_id", oppId), ("field_id", fieldId));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> AddPrerequisite(int oppId, int courseId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            await RunAsync("AddOpportunityPrerequisite", "Failed to add prerequisite", "Prerequisite course added.", ("opp_id", oppId), ("course_id", courseId));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> AddSkill(int oppId, int skillId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            await RunAsync("AddRequiredSkill", "Failed to add required skill", "Required skill added.", ("opp_id", oppId), ("skill_id", skillId));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> AddLanguage(int oppId, string languageReq)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (Clean(languageReq) == null) Fail("Failed to add language requirement: Enter the requirement.");
            else await RunAsync("AddLanguageRequirement", "Failed to add language requirement", "Language requirement added.",
                ("opp_id", oppId), ("language_req", languageReq.Trim()));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> AddDate(int oppId, DateTime? relevantDate)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (relevantDate == null) Fail("Failed to add date: Choose a date.");
            else await RunAsync("AddRelevantDate", "Failed to add date", "Relevant date added.", ("opp_id", oppId), ("relevant_date", relevantDate.Value.Date));
            return RedirectToAction("Requirements");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int oppId, string status)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (!OpportunityStatuses.Contains(status)) Fail("Failed to change status: Choose a status from the list.");
            else await RunAsync("UpdateOpportunityStatus", "Failed to change status", $"Opportunity is now {status}.", ("opp_id", oppId), ("status", status));
            return RedirectToAction("Requirements");
        }

        // Program Coordinator: follow participations. UpdateMobilityStatus, UpdateProgramParticipation,
        // RecordCourseEquivalency, DecideCourseEquivalency, LinkFundingToMobility and GetTransferredCredits(@part_id).
        public async Task<IActionResult> Participations(int? partId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            var mobilities = await Lists.Mobilities();
            var programs = await Lists.ProgramParticipations();
            string? noMobility = mobilities.Count == 0 ? "There are no mobility participations yet." : null;
            FormField Mob() => FormField.Select("partId", "Mobility", mobilities);

            var pending = await _context.CourseEquivalencies.AsNoTracking()
                .Where(c => c.ApprovalStatus == "Pending")
                .OrderBy(c => c.PartId)
                .Select(c => new { c.PartId, c.HostCourseTitle, Student = c.Part.Part.App.Student.Person.FullName })
                .ToListAsync();
            var pendingChoices = pending.Select((c, i) => new LookupItem(i, $"#{c.PartId} {c.Student}: {c.HostCourseTitle}")).ToList();

            var facts = new List<(string, string)>();
            if (partId.HasValue && mobilities.Any(m => m.Id == partId))
            {
                var (credits, error) = await TryScalarAsync("SELECT dbo.GetTransferredCredits(@id)",
                    "Could not read the transferred credits", new SqlParameter("@id", partId.Value));
                facts.Add(("Approved transferred credits", error ?? (credits == null ? "0" : Convert.ToDecimal(credits).ToString("0.0"))));
            }

            return View("ActionPage", new ActionPage
            {
                Title = "Participations & Credit Transfer",
                Intro = "Update the status of mobilities and program participations, record and decide course equivalencies, and link funding.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "mobstatus", Button = "Update mobility status", Action = "UpdateMobilityStatus", Submit = "Save status", Unavailable = noMobility,
                        Help = "Leave a box empty to keep its current value.",
                        Fields =
                        {
                            Mob(),
                            new("preTravelStatus", "Before travel", "text", false) { MaxLength = 50 },
                            new("duringStatus", "During the mobility", "text", false) { MaxLength = 50 },
                            new("postStatus", "After the mobility", "text", false) { MaxLength = 50 },
                            new("finalOutcome", "Final outcome", "textarea", false) { MaxLength = 300 }
                        }
                    },
                    new ActionForm
                    {
                        Id = "progstatus", Button = "Update program participation", Action = "UpdateProgramParticipation", Submit = "Save status",
                        Unavailable = programs.Count == 0 ? "There are no short program participations yet." : null,
                        Help = "Leave a box empty to keep its current value.",
                        Fields =
                        {
                            FormField.Select("partId", "Participation", programs),
                            new("paymentStatus", "Payment", "text", false) { MaxLength = 30 },
                            new("visaStatus", "Visa", "text", false) { MaxLength = 30 },
                            new("travelStatus", "Travel", "text", false) { MaxLength = 30 }
                        }
                    },
                    new ActionForm
                    {
                        Id = "recordeq", Button = "Record course equivalency", Action = "RecordEquivalency", Submit = "Record equivalency", Unavailable = noMobility,
                        Fields =
                        {
                            Mob(),
                            new("hostCourseTitle", "Course at the host university") { MaxLength = 150 },
                            new("hostCredits", "Host credits", "decimal") { Min = "0.1" },
                            new("transferredCredits", "Credits to transfer", "decimal"),
                            FormField.Select("giuCourseId", "Equivalent GIU course", await Lists.Courses())
                        }
                    },
                    new ActionForm
                    {
                        Id = "decideeq", Button = "Decide course equivalency", Action = "DecideEquivalency", Submit = "Save decision",
                        Unavailable = pending.Count == 0 ? "There are no course equivalencies waiting for a decision." : null,
                        Fields = { FormField.Select("pendingIndex", "Course equivalency", pendingChoices), FormField.Choice("approvalStatus", "Decision", new[] { "Approved", "Rejected" }) }
                    },
                    new ActionForm
                    {
                        Id = "fund", Button = "Link funding", Action = "LinkFunding", Submit = "Link funding", Unavailable = noMobility,
                        Fields = { Mob(), FormField.Select("fundId", "Funding opportunity", await Lists.FundingOpportunities()) }
                    }
                },
                Reports =
                {
                    new ReportSection
                    {
                        Id = "credits", Title = "Transferred credits",
                        Description = "Total credits of the approved course equivalencies of a mobility.",
                        Unavailable = noMobility,
                        Fields = { FormField.Select("partId", "Mobility", mobilities, partId) },
                        Shown = facts.Count > 0, Facts = facts
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateMobilityStatus(int partId, string? preTravelStatus, string? duringStatus, string? postStatus, string? finalOutcome)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (new[] { preTravelStatus, duringStatus, postStatus, finalOutcome }.All(v => Clean(v) == null))
                Fail("Failed to update mobility: Fill in at least one status.");
            else await RunAsync("UpdateMobilityStatus", "Failed to update mobility", "Mobility status updated.",
                ("part_id", partId), ("pre_travel_status", Clean(preTravelStatus)), ("during_status", Clean(duringStatus)),
                ("post_status", Clean(postStatus)), ("final_outcome", Clean(finalOutcome)));
            return RedirectToAction("Participations");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProgramParticipation(int partId, string? paymentStatus, string? visaStatus, string? travelStatus)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (new[] { paymentStatus, visaStatus, travelStatus }.All(v => Clean(v) == null))
                Fail("Failed to update participation: Fill in at least one status.");
            else await RunAsync("UpdateProgramParticipation", "Failed to update participation", "Participation updated.",
                ("part_id", partId), ("payment_status", Clean(paymentStatus)), ("visa_status", Clean(visaStatus)), ("travel_status", Clean(travelStatus)));
            return RedirectToAction("Participations");
        }

        [HttpPost]
        public async Task<IActionResult> RecordEquivalency(int partId, string hostCourseTitle, decimal hostCredits, decimal transferredCredits, int giuCourseId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (Clean(hostCourseTitle) == null) Fail("Failed to record equivalency: Enter the host course title.");
            else if (hostCredits <= 0) Fail("Failed to record equivalency: Host credits must be greater than 0.");
            else if (transferredCredits < 0 || transferredCredits > hostCredits) Fail("Failed to record equivalency: Transferred credits must be between 0 and host credits.");
            else await RunAsync("RecordCourseEquivalency", "Failed to record equivalency", "Course equivalency recorded.",
                ("part_id", partId), ("host_course_title", hostCourseTitle.Trim()), ("host_credits", hostCredits),
                ("transferred_credits", transferredCredits), ("giu_course_id", giuCourseId));
            return RedirectToAction("Participations", new { partId });
        }

        [HttpPost]
        public async Task<IActionResult> DecideEquivalency(int pendingIndex, string approvalStatus)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            // The list is rebuilt in the same order as on the page, so the chosen index points at the same record.
            var pending = await _context.CourseEquivalencies.AsNoTracking()
                .Where(c => c.ApprovalStatus == "Pending")
                .OrderBy(c => c.PartId)
                .Select(c => new { c.PartId, c.HostCourseTitle })
                .ToListAsync();
            if (pendingIndex < 0 || pendingIndex >= pending.Count)
            {
                Fail("Failed to record decision: That course equivalency is no longer waiting for a decision. Reload the page.");
                return RedirectToAction("Participations");
            }
            if (approvalStatus != "Approved" && approvalStatus != "Rejected")
            {
                Fail("Failed to record decision: Choose Approved or Rejected.");
                return RedirectToAction("Participations");
            }
            var chosen = pending[pendingIndex];
            await RunAsync("DecideCourseEquivalency", "Failed to record decision", $"Course equivalency {approvalStatus.ToLower()}.",
                ("part_id", chosen.PartId), ("host_course_title", chosen.HostCourseTitle), ("approval_status", approvalStatus));
            return RedirectToAction("Participations", new { partId = chosen.PartId });
        }

        [HttpPost]
        public async Task<IActionResult> LinkFunding(int partId, int fundId)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            await RunAsync("LinkFundingToMobility", "Failed to link funding", "Funding linked to the mobility.", ("fund_id", fundId), ("part_id", partId));
            return RedirectToAction("Participations");
        }

        // GetApplicationStatsByType() and NotifyUpcomingDeadlines(@days_ahead)
        public async Task<IActionResult> Statistics()
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;

            var (stats, error) = await TryQueryAsync("SELECT * FROM dbo.GetApplicationStatsByType()", "Could not load the statistics");
            return View("ActionPage", new ActionPage
            {
                Title = "Application Statistics & Reminders",
                Intro = "See how many applications each kind of opportunity receives, and remind students about deadlines that are coming up.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "remind", Button = "Send deadline reminders", Action = "NotifyDeadlines", Submit = "Send reminders",
                        Confirm = "Send a reminder to every student concerned?",
                        Help = "Students get a notification for each opportunity whose applications close within this many days.",
                        Fields = { new("daysAhead", "Within the next (days)", "number") { Value = "7" } }
                    }
                },
                Reports =
                {
                    new ReportSection { Id = "stats", Title = "Applications by opportunity type", Table = stats, Error = error, EmptyMessage = "There are no applications yet." }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> NotifyDeadlines(int daysAhead)
        {
            if (Deny(CoordinatorRole) is { } denied) return denied;
            if (daysAhead < 0) Fail("Failed to send reminders: The number of days cannot be negative.");
            else await RunAsync("NotifyUpcomingDeadlines", "Failed to send reminders", "Reminders sent.", ("days_ahead", daysAhead));
            return RedirectToAction("Statistics");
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
            if (!LocationModes.Contains(locationMode))
            {
                Fail("Failed to submit topic: Choose a valid location mode from the list.");
                return RedirectToAction("SubmitTopic");
            }
            if (appCloseDate < appOpenDate)
            {
                Fail("Failed to submit topic: The closing date must be on or after the opening date.");
                return RedirectToAction("SubmitTopic");
            }
            if (capacity <= 0)
            {
                Fail("Failed to submit topic: Capacity must be greater than 0.");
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
